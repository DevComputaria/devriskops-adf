using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Adf.Core;

internal enum CaseOperation { Approve, Execute, ExecuteLive, Verify, VerifyLive, RollbackLive }

// Stable presentation contract only. The engine commits decisions before this code
// sees them; HTTP statuses never authorize, mutate, or retry an action.
internal static class HttpContract
{
    private const string CorrelationHeader="X-ADF-Correlation-Id";
    private const string CorrelationKey="adf.http.correlation";
    internal static void Begin(HttpContext context)
    {
        // Always generate server-side; never echo untrusted request headers.
        var id=Guid.NewGuid().ToString("N");
        context.Items[CorrelationKey]=id;
        context.Response.Headers[CorrelationHeader]=id;
    }
    internal static string CorrelationId(HttpContext context)=>(string)context.Items[CorrelationKey]!;
    internal static void RequireValue(string? value)
    {
        if(string.IsNullOrWhiteSpace(value))throw new ArgumentException("Required value missing.");
    }

    // Only resolve a case for an already authenticated and role-authorized request.
    // Never claim a client-supplied route value or unknown ID is an existing case.
    internal static string? ExistingCaseId(HttpContext context)
    {
        if(!context.Items.ContainsKey("actor") || context.GetRouteValue("id") is not string id ||
            !Guid.TryParseExact(id,"N",out _))return null;
        try{return context.RequestServices.GetRequiredService<DefenseEngine>().Get(id).Id;}
        catch(Exception){return null;} // best-effort metadata must not mask the original error
    }

    private static string Message(string code)=>code switch
    {
        "AUTHENTICATION_REQUIRED"=>"Missing or invalid credentials",
        "ROLE_FORBIDDEN"=>"Role is not permitted for this operation",
        "INVALID_REQUEST"=>"Invalid request",
        "NOT_FOUND"=>"Not found",
        "METHOD_NOT_ALLOWED"=>"Method not allowed",
        "PAYLOAD_TOO_LARGE"=>"Request body too large",
        "UNSUPPORTED_MEDIA_TYPE"=>"Unsupported media type",
        "STATE_CONFLICT"=>"Operation not valid in current state",
        "POLICY_DENIED"=>"Policy denied the operation",
        "LIVE_PREFLIGHT_UNAVAILABLE"=>"Live preflight failed; no mutation authorized",
        "TARGET_STATE_CONFLICT"=>"Live target is not in the expected state",
        "ACTION_UNCERTAIN"=>"Action state requires manual reconciliation; do not retry",
        "VERIFICATION_PENDING"=>"Independent verification pending or state drift detected",
        "VERIFICATION_FAILED"=>"Independent verification failed",
        "VERIFICATION_UNAVAILABLE"=>"Independent verification unavailable",
        "SERVICE_UNAVAILABLE"=>"Service unavailable",
        "INTERNAL_ERROR"=>"Internal error",
        _=>"Request failed"
    };

    private static IResult Error(HttpContext context,int status,string code,string? caseId=null,string? stage=null)=>
        Results.Json(new {error=Message(code),reasonCode=code,caseId,correlationId=CorrelationId(context),stage},statusCode:status);

    internal static Task Write(HttpContext context,int status,string code,string? caseId=null)
    {
        context.Response.ContentLength=null;
        return Error(context,status,code,caseId).ExecuteAsync(context);
    }

    internal static Task WriteStatus(HttpContext context,int status)
    {
        string code=status switch
        {
            400=>"INVALID_REQUEST",401=>"AUTHENTICATION_REQUIRED",403=>"ROLE_FORBIDDEN",
            404=>"NOT_FOUND",405=>"METHOD_NOT_ALLOWED",409=>"STATE_CONFLICT",
            413=>"PAYLOAD_TOO_LARGE",415=>"UNSUPPORTED_MEDIA_TYPE",503=>"SERVICE_UNAVAILABLE",
            500=>"INTERNAL_ERROR",_=>"HTTP_ERROR"
        };
        return Write(context,status,code,status is 401 or 403 or 404?null:ExistingCaseId(context));
    }

    internal static IResult Outcome(HttpContext context,CaseSnapshot snapshot,CaseOperation operation)
    {
        IResult Reject(int status,string code)=>Error(context,status,code,snapshot.Id,snapshot.Stage);
        // Only classify a denial on the operation that evaluates the policy. GETs and
        // duplicate event ingestion still return the snapshot, including denied cases.
        if((operation is CaseOperation.Approve or CaseOperation.Execute or CaseOperation.ExecuteLive) &&
            snapshot.Stage=="denied" && snapshot.Decision is {Allowed:false} decision)
        {
            // These two messages are fixed by DefenseEngine; no provider response text
            // is exposed. OpaPolicy combines veto/malformed/unavailable as one denial.
            if(operation==CaseOperation.ExecuteLive && decision.Reason=="live preflight failed")
                return Reject(503,"LIVE_PREFLIGHT_UNAVAILABLE");
            if(operation==CaseOperation.ExecuteLive && decision.Reason=="invalid or already stopped target")
                return Reject(409,"TARGET_STATE_CONFLICT");
            return Reject(403,"POLICY_DENIED");
        }
        if((operation is CaseOperation.ExecuteLive or CaseOperation.RollbackLive) &&
            snapshot.LiveAction?.State is ("prepared" or "rollback-prepared" or "uncertain"))
            return Reject(409,"ACTION_UNCERTAIN");
        if(operation is CaseOperation.Verify or CaseOperation.VerifyLive)
        {
            return snapshot.Verification?.Status switch
            {
                "simulation-record-verified" or "live-replica-count-verified"=>Results.Ok(snapshot),
                "live-verification-unavailable"=>Reject(503,"VERIFICATION_UNAVAILABLE"),
                "live-verification-pending-or-drift"=>Reject(409,"VERIFICATION_PENDING"),
                _=>Reject(409,"VERIFICATION_FAILED")
            };
        }
        return Results.Ok(snapshot);
    }
}
