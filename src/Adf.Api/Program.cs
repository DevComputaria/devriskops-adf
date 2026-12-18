using System.Security.Cryptography;
using System.Text;
using Adf.Core;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OpenTelemetry.Metrics;

var builder=WebApplication.CreateBuilder(args);
string Required(string name)=>Environment.GetEnvironmentVariable(name) ?? throw new InvalidOperationException($"Set {name}.");
if(Environment.GetEnvironmentVariable("ADF_LAB_MODE")!="true")throw new InvalidOperationException("Only explicit lab mode is available.");
var analyst=Required("ADF_ANALYST_TOKEN");
var reviewer=Required("ADF_REVIEWER_TOKEN");
if(analyst.Length<24 || reviewer.Length<24 || analyst==reviewer)
    throw new InvalidOperationException("Provide two distinct lab tokens of at least 24 characters.");
builder.WebHost.UseUrls(Environment.GetEnvironmentVariable("ADF_LISTEN")??"http://127.0.0.1:8080");
builder.WebHost.ConfigureKestrel(o=>o.Limits.MaxRequestBodySize=16384);
builder.Services.ConfigureHttpJsonOptions(o=>o.SerializerOptions.UnmappedMemberHandling=System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow);
// Binding failures must use the same redacted contract in Development and Production.
builder.Services.Configure<Microsoft.AspNetCore.Routing.RouteHandlerOptions>(o=>o.ThrowOnBadRequest=true);
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddSingleton(_=>new Journal(Environment.GetEnvironmentVariable("ADF_JOURNAL")??"data/cases.jsonl"));
builder.Services.AddSingleton<IInvestigator,FixtureInvestigator>();
bool liveEnabled=builder.Services.AddLiveServices();
var opaUrl=Environment.GetEnvironmentVariable("ADF_OPA_URL");
var opaHealthClient=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(2)};
builder.Services.AddSingleton<IPolicy>(sp=>{
    IPolicy baseline=new LabPolicy();
    if(sp.GetService<ILiveActuator>() is {} actuator)baseline=new KubernetesLabPolicy(baseline,actuator);
    var url=opaUrl;
    if(string.IsNullOrWhiteSpace(url)){if(liveEnabled)throw new InvalidOperationException("Live lab requires OPA.");return baseline;}
    // Operator-supplied endpoint only; disable redirection.
    if(!Uri.TryCreate(url,UriKind.Absolute,out var endpoint) || endpoint.Scheme is not ("http" or "https") || (liveEnabled && !endpoint.IsLoopback))
        throw new InvalidOperationException("Invalid OPA URL.");
    return new OpaPolicy(baseline,new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}),endpoint);
});
builder.Services.AddSingleton<DefenseEngine>();
builder.Services.AddContextServices();
if(!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT")))
{
    builder.Services.AddOpenTelemetry().ConfigureResource(r=>r.AddService("devriskops-adf"))
        .WithTracing(t=>t.AddSource(AdfTelemetry.Name).AddOtlpExporter())
        .WithMetrics(m=>m.AddMeter(AdfTelemetry.Name).AddOtlpExporter());
}
var app=builder.Build();
_ = app.Services.GetRequiredService<ContextCollector>();
_ = app.Services.GetRequiredService<IAdvisoryProvider>();
_ = app.Services.GetRequiredService<DefenseEngine>().List(); // load/validate ledger at startup
bool Matches(string supplied,string expected)=>
    CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(supplied)),
        SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
app.Use(async(context,next)=>{
    HttpContract.Begin(context);
    try
    {
        if(!context.Request.Path.StartsWithSegments("/health"))
        {
            string token=context.Request.Headers["X-ADF-Token"].ToString();
            string? actor=Matches(token,analyst)?"analyst":Matches(token,reviewer)?"reviewer":null;
            if(actor is null){await HttpContract.Write(context,401,"AUTHENTICATION_REQUIRED");return;}
            // Normalize the optional trailing slash used by endpoint routing.
            var path=(context.Request.Path.Value??"").TrimEnd('/');
            if(context.Request.Method!="GET")
            {
                bool reviewerAction=path.EndsWith("/approve",StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith("/execute",StringComparison.OrdinalIgnoreCase) || path.EndsWith("/rollback",StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith("/execute-live",StringComparison.OrdinalIgnoreCase) || path.EndsWith("/rollback-live",StringComparison.OrdinalIgnoreCase);
                if((reviewerAction && actor!="reviewer")||(!reviewerAction && actor!="analyst"))
                {await HttpContract.Write(context,403,"ROLE_FORBIDDEN");return;}
            }
            context.Items["actor"]=actor;
        }
        await next(context);
        // Normalize empty status results (e.g. readiness, routing/method errors).
        if(!context.Response.HasStarted && context.Response.StatusCode>=400)
            await HttpContract.WriteStatus(context,context.Response.StatusCode);
    }
    catch(BadHttpRequestException ex) when(!context.Response.HasStarted)
    {await HttpContract.WriteStatus(context,ex.StatusCode);}
    catch(KeyNotFoundException) when(!context.Response.HasStarted)
    {await HttpContract.Write(context,404,"NOT_FOUND");}
    catch(ArgumentException) when(!context.Response.HasStarted)
    {await HttpContract.Write(context,400,"INVALID_REQUEST",HttpContract.ExistingCaseId(context));}
    catch(InvalidOperationException) when(!context.Response.HasStarted)
    {await HttpContract.Write(context,409,"STATE_CONFLICT",HttpContract.ExistingCaseId(context));}
    catch(OperationCanceledException) when(context.RequestAborted.IsCancellationRequested)
    { /* A disconnected caller cannot receive an error; action state remains in the journal. */ }
    catch(Exception ex) when(!context.Response.HasStarted)
    {
        bool unavailable=ex is IOException or HttpRequestException or OperationCanceledException;
        // Never write exception text, request bodies, credential headers or stack traces to the response/log.
        app.Logger.LogError("ADF request failed ({FailureType}); correlation {CorrelationId}",ex.GetType().Name,HttpContract.CorrelationId(context));
        await HttpContract.Write(context,unavailable?503:500,unavailable?"SERVICE_UNAVAILABLE":"INTERNAL_ERROR",HttpContract.ExistingCaseId(context));
    }
});
static string Actor(HttpContext c)=>(string)c.Items["actor"]!;
app.MapGet("/health/start",()=>Results.Ok(new{status="started"}));
app.MapGet("/health/live",()=>Results.Ok(new{status="live"}));
app.MapGet("/health/read",async (DefenseEngine engine)=>{
    try{
        _ = engine.List();
        if(!string.IsNullOrWhiteSpace(opaUrl)){
            using var response=await opaHealthClient.GetAsync(new Uri(new Uri(opaUrl),"/health"));
            if(!response.IsSuccessStatusCode)return Results.StatusCode(503);
        }
        return Results.Ok(new{status="ready",simulationOnly=!liveEnabled});
    }
    catch(Exception e) when(e is InvalidOperationException or HttpRequestException or OperationCanceledException){return Results.StatusCode(503);}
});
app.MapGet("/info",()=>new{name="DevRiskOps ADF",version="0.2.0",mode=liveEnabled?"kubernetes-lab":"simulation",provider="deterministic"});
app.MapGet("/diag",()=>new{simulationOnly=!liveEnabled,productionReady=false,policy="lab-v1",externalActions=liveEnabled});
app.MapGet("/cases",(DefenseEngine e)=>e.List());
app.MapGet("/cases/{id}",(string id,DefenseEngine e)=>e.Get(id));
app.MapPost("/events",(SecurityEvent ev,DefenseEngine e)=>e.Ingest(ev));
app.MapPost("/cases/{id}/enrich",async (string id,DefenseEngine e,ContextCollector collector,HttpContext c)=>{
    var snapshot=e.Get(id);
    if(snapshot.Stage is not ("observed" or "investigated"))throw new InvalidOperationException("Context stage closed.");
    var context=await collector.CollectAsync(snapshot,c.RequestAborted);
    return e.AttachContext(id,context);
});
app.MapPost("/cases/{id}/advise",async (string id,DefenseEngine e,IAdvisoryProvider advisor,HttpContext c)=>{
    var snapshot=e.Get(id);
    if(snapshot.Stage!="investigated")throw new InvalidOperationException("Investigation required.");
    var result=await advisor.AdviseAsync(snapshot,c.RequestAborted);
    return e.AttachAdvisory(id,result);
});
app.MapPost("/cases/{id}/investigate",(string id,DefenseEngine e,HttpContext c)=>e.Investigate(id,c.RequestAborted));
app.MapPost("/cases/{id}/propose",(string id,ProposeRequest r,DefenseEngine e,HttpContext c)=>{
    if(r.Mode is not ("simulate" or "kubernetes-lab"))throw new ArgumentException("Unsupported mode.");
    return e.Propose(id,r.TtlSeconds,Actor(c),r.Mode);
});
app.MapPost("/cases/{id}/approve",(string id,ApprovalRequest r,DefenseEngine e,HttpContext c)=>{
    HttpContract.RequireValue(r.ProposalId);HttpContract.RequireValue(r.Binding);
    return HttpContract.Outcome(c,e.Approve(id,r.ProposalId,r.Binding,Actor(c)),CaseOperation.Approve);
});
app.MapPost("/cases/{id}/execute",(string id,ExecuteRequest r,DefenseEngine e,HttpContext c)=>{
    HttpContract.RequireValue(r.ProposalId);
    return HttpContract.Outcome(c,e.Execute(id,r.ProposalId,Actor(c)),CaseOperation.Execute);
});
app.MapPost("/cases/{id}/verify",(string id,DefenseEngine e,HttpContext c)=>HttpContract.Outcome(c,e.Verify(id),CaseOperation.Verify));
app.MapPost("/cases/{id}/rollback",(string id,DefenseEngine e,HttpContext c)=>e.Rollback(id,Actor(c)));
app.MapPost("/cases/{id}/execute-live",(string id,ExecuteRequest r,DefenseEngine e,HttpContext c)=>{
    HttpContract.RequireValue(r.ProposalId);
    return HttpContract.Outcome(c,e.ExecuteLive(id,r.ProposalId,Actor(c)),CaseOperation.ExecuteLive);
});
app.MapPost("/cases/{id}/verify-live",(string id,DefenseEngine e,HttpContext c)=>HttpContract.Outcome(c,e.VerifyLive(id),CaseOperation.VerifyLive));
app.MapPost("/cases/{id}/rollback-live",(string id,DefenseEngine e,HttpContext c)=>HttpContract.Outcome(c,e.RollbackLive(id,Actor(c)),CaseOperation.RollbackLive));
app.Run();

record ProposeRequest(int TtlSeconds,string Mode="simulate");
record ApprovalRequest(string ProposalId,string Binding);
record ExecuteRequest(string ProposalId);
