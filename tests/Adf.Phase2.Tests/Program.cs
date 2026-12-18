using Adf.Core;
using System.Net;
using System.Text;
using System.Text.Json;

var dir=Path.Combine(Path.GetTempPath(),"adf-phase2-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(dir);
var clock=new Clock();
const string uid="00000000-0000-0000-0000-000000000001";
var handler=new KubeHandler(uid);
using var http=new HttpClient(handler);
var actuator=new KubernetesScaleActuator(new BoundedJsonClient(http),()=>"lab-test-token",uid);
int checks=0;
void Check(bool ok,string name){if(!ok)throw new Exception("FAIL "+name);checks++;Console.WriteLine("PASS "+name);}
void Denied(Action action,string name){try{action();}catch(InvalidOperationException){Check(true,name);return;}throw new Exception("FAIL "+name);}
try
{
    using var j=new Journal(Path.Combine(dir,"cases.jsonl"));
    var e=new DefenseEngine(j,new FixtureInvestigator(),new KubernetesLabPolicy(new LabPolicy(),actuator),clock,actuator);
    string NewCase(string nonce){
        var c=e.Ingest(new(nonce,clock.GetUtcNow(),"deception","honeytoken_used","lab-api",nonce,1));
        e.Investigate(c.Id,CancellationToken.None);return c.Id;
    }
    var id=NewCase("live1");
    var p=e.Propose(id,30,"analyst","kubernetes-lab").Proposal!;
    Check(p.Scope==actuator.Scope,"UID-bound proposal");
    Denied(()=>e.ExecuteLive(id,p.Id,"reviewer"),"approval required");
    Denied(()=>e.Approve(id,p.Id,"wrong","reviewer"),"binding required");
    Check(e.Approve(id,p.Id,p.Binding,"reviewer").Stage=="authorized","live approval");
    Denied(()=>e.ExecuteLive(id,p.Id,"analyst"),"reviewer execution");
    Denied(()=>e.Execute(id,p.Id,"reviewer"),"simulation endpoint cannot execute live");
    Check(e.ExecuteLive(id,p.Id,"reviewer").LiveAction?.State=="applied" && handler.Replicas==0,"real Scale HTTP PUT contract");
    Check(handler.Puts==1,"one mutation");
    e.ExecuteLive(id,p.Id,"reviewer");Check(handler.Puts==1,"no replay");
    Check(e.VerifyLive(id).Verification?.Status=="live-replica-count-verified","independent scale GET");
    clock.Advance(31);e.RollbackExpired();
    Check(handler.Replicas==2 && e.Get(id).LiveAction?.State=="rolled-back","TTL restores original replicas");
    Check(e.VerifyLive(id).Verification?.Status=="live-replica-count-verified","rollback verification");
    var second=NewCase("live2");var p2=e.Propose(second,30,"analyst","kubernetes-lab").Proposal!;
    e.Approve(second,p2.Id,p2.Binding,"reviewer");handler.FailAfterWrite=true;
    Check(e.ExecuteLive(second,p2.Id,"reviewer").LiveAction?.State=="uncertain","ambiguous mutation journaled");
    Denied(()=>e.RollbackLive(second,"reviewer"),"no blind rollback");
    int count=handler.Puts;e.ExecuteLive(second,p2.Id,"reviewer");Check(handler.Puts==count,"no blind replay");
    var third=NewCase("live3");Denied(()=>e.Propose(third,30,"analyst","kubernetes-lab"),"uncertain target locked");
    Console.WriteLine($"{checks} phase 2 checks passed");
}
finally{Directory.Delete(dir,true);}
sealed class Clock:TimeProvider
{
    private DateTimeOffset now=new(2026,1,1,0,0,0,TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow()=>now;
    public void Advance(int seconds)=>now=now.AddSeconds(seconds);
}
sealed class KubeHandler(string uid):HttpMessageHandler
{
    public int Replicas=2,Puts=0;
    public bool FailAfterWrite=false;
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
    {
        if(request.RequestUri?.AbsoluteUri!="https://kubernetes.default.svc/apis/apps/v1/namespaces/adf-lab/deployments/adf-quarantine-target/scale" ||
            request.Headers.Authorization?.Scheme!="Bearer")throw new Exception("Unexpected endpoint/auth");
        if(request.Method==HttpMethod.Put)
        {
            using var doc=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            var root=doc.RootElement;var meta=root.GetProperty("metadata");
            if(meta.GetProperty("uid").GetString()!=uid || meta.GetProperty("resourceVersion").GetString()!=(Puts+1).ToString())throw new Exception("Missing UID/CAS");
            Replicas=root.GetProperty("spec").GetProperty("replicas").GetInt32();Puts++;
            if(FailAfterWrite)throw new HttpRequestException("ambiguous test response");
        }
        else if(request.Method!=HttpMethod.Get)throw new Exception("Unexpected method");
        object spec=Replicas==0?new object():new{replicas=Replicas};
        return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(new{metadata=new{uid,resourceVersion=(Puts+1).ToString()},spec,status=new{replicas=Replicas}}),Encoding.UTF8,"application/json")};
    }
}
