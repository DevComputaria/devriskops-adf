using System.Net.Http.Json;
using System.Text.Json;

namespace Adf.Core;

public interface IPolicy
{
    PolicyDecision Evaluate(Proposal proposal, Approval approval, DateTimeOffset now);
}
public sealed class LabPolicy : IPolicy
{
    public const string Version = "lab-v1";
    private readonly HashSet<string> _targets;
    public LabPolicy(IEnumerable<string>? targets=null) => _targets=new(targets??new[]{"lab-api"},StringComparer.Ordinal);
    public PolicyDecision Evaluate(Proposal p, Approval a, DateTimeOffset now)
    {
        bool allowed = p.Mode=="simulate" && p.Action=="temporary-containment" &&
            p.PolicyVersion==Version && _targets.Contains(p.Target) &&
            p.TtlSeconds is >= 5 and <= 300 && p.ExpiresAt>now &&
            a.ProposalId==p.Id && a.Binding==p.Binding &&
            a.Actor=="reviewer" && a.Actor!=p.RequestedBy &&
            a.ApprovedAt<=now && a.ApprovedAt<p.ExpiresAt;
        return new(allowed,allowed?"bounded simulation allowed":"denied by lab policy",Version,now);
    }
}

// Optional additional veto. A local policy must first allow; an OPA error or undefined
// result always denies. URL is deployment-owned configuration, never case/model input.
public sealed class OpaPolicy(IPolicy baseline, HttpClient http, Uri endpoint) : IPolicy
{
    public PolicyDecision Evaluate(Proposal p, Approval a, DateTimeOffset now)
    {
        var local=baseline.Evaluate(p,a,now);
        if(!local.Allowed)return local;
        try
        {
            using var ct=new CancellationTokenSource(TimeSpan.FromSeconds(3));
            using var response=http.PostAsJsonAsync(endpoint,new { input=new {
                mode=p.Mode, action=p.Action, target=p.Target, policy_version=p.PolicyVersion, scope=p.Scope,
                ttl_seconds=p.TtlSeconds, expires_unix=p.ExpiresAt.ToUnixTimeSeconds(),
                now_unix=now.ToUnixTimeSeconds(), proposal_id=p.Id, binding=p.Binding,
                approved_proposal_id=a.ProposalId, approved_binding=a.Binding, actor=a.Actor, requested_by=p.RequestedBy
            }},ct.Token).GetAwaiter().GetResult();
            if(!response.IsSuccessStatusCode) return Deny(now,p.PolicyVersion);
            using var json=JsonDocument.Parse(response.Content.ReadAsStringAsync(ct.Token).GetAwaiter().GetResult());
            bool allowed=json.RootElement.TryGetProperty("result",out var result) && result.ValueKind==JsonValueKind.True;
            return allowed?new(true,"local and OPA policies allowed",p.PolicyVersion,now):Deny(now,p.PolicyVersion);
        }
        catch (Exception e) when(e is HttpRequestException or OperationCanceledException or JsonException or InvalidOperationException)
        { return Deny(now,p.PolicyVersion); }
    }
    private static PolicyDecision Deny(DateTimeOffset now,string version)=>new(false,"OPA missing, errored or denied",version,now);
}
