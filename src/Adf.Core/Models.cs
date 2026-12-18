using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Adf.Core;

public sealed record SecurityEvent(string EventId, DateTimeOffset OccurredAt, string Domain,
    string Kind, string AssetId, string CorrelationId, int Count);
public sealed record Finding(string RuleId, string Description, string Severity, string[] EvidenceIds);
public sealed record AgentExecution(string Agent, string Status, string[] EvidenceIds, string[] FindingIds);
public sealed record Plan(string[] Agents, int ToolBudget, string Provider, AgentExecution[] Executions);
public sealed record Assessment(int AutomationScore, string ThreatConfidence, string BusinessImpact,
    string TelemetryConfidence, Finding[] Findings, Plan Plan);
public sealed record Proposal(string Id, string CaseId, string Target, string Action,
    string Mode, string PolicyVersion, string RequestedBy, DateTimeOffset ExpiresAt, int TtlSeconds)
{
    public string Binding => Hashing.Sha(JsonSerializer.Serialize(new {
        Id, CaseId, Target, Action, Mode, PolicyVersion, RequestedBy, ExpiresAt, TtlSeconds
    }));
}
public sealed record Approval(string ProposalId, string Binding, string Actor, DateTimeOffset ApprovedAt);
public sealed record PolicyDecision(bool Allowed, string Reason, string Version, DateTimeOffset At);
public sealed record Simulation(string ProposalId, string Target, DateTimeOffset At, DateTimeOffset EndsAt,
    string Result, string Binding, bool RolledBack = false);
public sealed record Verification(string Status, string Method, DateTimeOffset At);
public sealed record CaseSnapshot(string Id, string CorrelationId, string AssetId, string Stage,
    SecurityEvent[] Events, Assessment? Assessment = null, Proposal? Proposal = null,
    Approval? Approval = null, PolicyDecision? Decision = null, Simulation? Simulation = null,
    Verification? Verification = null);
public static class Hashing
{
    public static string Sha(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}

public static class Input
{
    private static readonly Regex Slug = new("^[a-zA-Z0-9][a-zA-Z0-9_.:-]{0,95}$", RegexOptions.CultureInvariant);
    private static readonly Dictionary<string, string> AllowedKinds = new(StringComparer.Ordinal)
    {
        ["api_burst"] = "web", ["identity_anomaly"] = "identity",
        ["honeytoken_used"] = "deception", ["telemetry_gap"] = "observability",
        ["runtime_anomaly"] = "runtime", ["cloud_permission_change"] = "cloud",
        ["baseline"] = "web"
    };
    public static void Check(SecurityEvent e, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(e);
        foreach (var v in new[]{e.EventId,e.AssetId,e.CorrelationId})
            if (v is null || !Slug.IsMatch(v)) throw new ArgumentException("Invalid event identifier.");
        if (e.Kind is null || !AllowedKinds.TryGetValue(e.Kind, out var domain) || domain != e.Domain)
            throw new ArgumentException("Unknown or inconsistent event kind/domain.");
        if (e.Count is < 1 or > 1000000 || e.OccurredAt > now.AddMinutes(5) || e.OccurredAt < now.AddDays(-7))
            throw new ArgumentException("Invalid count or event time.");
    }
}
