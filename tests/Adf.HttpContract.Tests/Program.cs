using Adf.Core;
using Microsoft.AspNetCore.Http;
using System.Text.Json;

// Test the real API's presentation mapping, not a duplicated mapping.
// No cluster, privileged actuator, network, or journal mutation is involved.
var context=new DefaultHttpContext();
HttpContract.Begin(context);
var now=DateTimeOffset.UtcNow;
var snapshot=new CaseSnapshot(Guid.NewGuid().ToString("N"),"fixture-correlation","lab-api","denied",Array.Empty<SecurityEvent>());
int checks=0;
void Check(CaseOperation operation,CaseSnapshot s,int expected,string? code=null)
{
    var result=HttpContract.Outcome(context,s,operation);
    if(result is not IStatusCodeHttpResult status || status.StatusCode!=expected)
        throw new Exception($"Unexpected HTTP mapping for {operation}/{s.Stage}");
    if(code is not null)
    {
        if(result is not IValueHttpResult value)throw new Exception("Missing error envelope.");
        using var doc=JsonDocument.Parse(JsonSerializer.Serialize(value.Value));
        var root=doc.RootElement;
        if(root.GetProperty("reasonCode").GetString()!=code ||
            root.GetProperty("caseId").GetString()!=s.Id ||
            root.GetProperty("correlationId").GetString()!=HttpContract.CorrelationId(context))
            throw new Exception($"Unexpected reason code for {operation}/{s.Stage}");
    }
    checks++;
}
CaseSnapshot Denied(string reason)=>snapshot with{Decision=new(false,reason,"fixture",now)};
Check(CaseOperation.Approve,Denied("denied by lab policy"),403,"POLICY_DENIED");
Check(CaseOperation.Execute,Denied("OPA missing, errored or denied"),403,"POLICY_DENIED");
Check(CaseOperation.ExecuteLive,Denied("live preflight failed"),503,"LIVE_PREFLIGHT_UNAVAILABLE");
Check(CaseOperation.ExecuteLive,Denied("invalid or already stopped target"),409,"TARGET_STATE_CONFLICT");
Check(CaseOperation.ExecuteLive,Denied("OPA missing, errored or denied"),403,"POLICY_DENIED");
foreach(var state in new[]{"prepared","rollback-prepared","uncertain"})
{
    var action=new LiveAction("fixture","fixture-uid",1,0,0,state,now,"reviewer",now);
    var live=snapshot with{Stage="live-"+state,LiveAction=action};
    Check(CaseOperation.ExecuteLive,live,409,"ACTION_UNCERTAIN");
    Check(CaseOperation.RollbackLive,live,409,"ACTION_UNCERTAIN");
}
CaseSnapshot Verified(string status)=>snapshot with{Stage="verified",Verification=new(status,"fixture",now)};
Check(CaseOperation.Verify,Verified("simulation-record-verified"),200);
Check(CaseOperation.Verify,Verified("verification-failed"),409,"VERIFICATION_FAILED");
Check(CaseOperation.VerifyLive,Verified("live-replica-count-verified"),200);
Check(CaseOperation.VerifyLive,Verified("live-verification-pending-or-drift"),409,"VERIFICATION_PENDING");
Check(CaseOperation.VerifyLive,Verified("live-verification-unavailable"),503,"VERIFICATION_UNAVAILABLE");
Check(CaseOperation.VerifyLive,snapshot,409,"VERIFICATION_FAILED");
Check(CaseOperation.Approve,snapshot with{Stage="authorized"},200);
Console.WriteLine($"{checks} presentation mapping checks passed.");
