namespace Adf.Core;

public interface IInvestigator
{
    Assessment Investigate(SecurityEvent[] events, CancellationToken ct);
}

// First provider: deterministic, no LLM, no external tools or arbitrary execution.
public sealed class FixtureInvestigator : IInvestigator
{
    public Assessment Investigate(SecurityEvent[] events, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var findings = new List<Finding>();
        void Add(string id,string description,string severity,SecurityEvent[] evidence)
        {
            ct.ThrowIfCancellationRequested();
            if(evidence.Length>0) findings.Add(new(id,description,severity,evidence.Select(x=>x.EventId).Distinct().ToArray()));
        }
        Add("ATDF-001","API activity above the lab threshold; validate against baseline.","medium",
            events.Where(x=>x.Kind=="api_burst" && x.Count>=100).ToArray());
        Add("ATDF-005","Identity anomaly reported by sensor; corroboration required.","medium",events.Where(x=>x.Kind=="identity_anomaly").ToArray());
        Add("ATDF-011","Synthetic honeytoken access reported; investigate authorization.","high",events.Where(x=>x.Kind=="honeytoken_used").ToArray());
        Add("ATDF-017","Telemetry gap: missing data is not proof of safety.","medium",events.Where(x=>x.Kind=="telemetry_gap").ToArray());
        var signals=events.Where(x=>x.Kind is "api_burst" or "identity_anomaly" or "honeytoken_used" or "runtime_anomaly" or "cloud_permission_change").ToArray();
        if(signals.Length>=2 && signals.Select(x=>x.Domain).Distinct().Count()>=2 &&
            signals.Max(x=>x.OccurredAt)-signals.Min(x=>x.OccurredAt)<=TimeSpan.FromMinutes(10))
            Add("ATDF-018","Correlated signals in multiple domains within the lab's ten-minute window.","high",signals);
        // Lab heuristic, deliberately not a maliciousness probability.
        int score=Math.Min(10,signals.Select(x=>x.Domain).Distinct().Count()*2);
        bool gap=events.Any(x=>x.Kind=="telemetry_gap");
        bool severe=findings.Any(x=>x.Severity=="high");
        return new(score,severe?"corroboration_required":findings.Count>0?"low":"unknown",
            "unknown",gap?"incomplete":"unknown",findings.ToArray(),
            new(new[]{"planner","triage","correlation","reporting"},5,"deterministic-fixture"));
    }
}
