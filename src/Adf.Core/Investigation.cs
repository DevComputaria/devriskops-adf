namespace Adf.Core;

public interface IInvestigator
{
    Assessment Investigate(SecurityEvent[] events, CancellationToken ct);
}

// A bounded planner selects only installed read-only workers; the initial implementations
// are deterministic. This interface does not expose operating-system or cloud capabilities.
public interface IDefensiveWorker
{
    string Name { get; }
    Finding[] Run(IReadOnlyList<SecurityEvent> evidence, CancellationToken ct);
}
public sealed class DefensePlanner
{
    public const int WorkerBudget=5;
    public string[] Plan(IReadOnlyList<SecurityEvent> evidence)
    {
        var steps=new List<string>();
        if(evidence.Any(e=>e.Domain=="web"))steps.Add("web-triage");
        if(evidence.Any(e=>e.Domain=="identity"))steps.Add("identity-triage");
        if(evidence.Any(e=>e.Domain=="deception"))steps.Add("deception-triage");
        steps.Add("telemetry-verification");
        steps.Add("cross-domain-correlation");
        return steps.ToArray();
    }
}
internal sealed class RuleWorker(string name,string id,string description,string severity,
    Func<SecurityEvent,bool> predicate):IDefensiveWorker
{
    public string Name=>name;
    public Finding[] Run(IReadOnlyList<SecurityEvent> evidence,CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var ids=evidence.Where(predicate).Select(e=>e.EventId).Distinct().ToArray();
        return ids.Length==0?Array.Empty<Finding>():new[]{new Finding(id,description,severity,ids)};
    }
}
internal sealed class CorrelationWorker:IDefensiveWorker
{
    public string Name=>"cross-domain-correlation";
    public Finding[] Run(IReadOnlyList<SecurityEvent> evidence,CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var signals=FixtureInvestigator.Signals(evidence);
        if(signals.Length<2 || signals.Select(x=>x.Domain).Distinct().Count()<2 ||
            signals.Max(x=>x.OccurredAt)-signals.Min(x=>x.OccurredAt)>TimeSpan.FromMinutes(10))
            return Array.Empty<Finding>();
        return new[]{new Finding("ATDF-018","Correlated signals in multiple domains within the lab's ten-minute window.","high",signals.Select(x=>x.EventId).Distinct().ToArray())};
    }
}
public sealed class FixtureInvestigator : IInvestigator
{
    private readonly DefensePlanner _planner=new();
    private readonly Dictionary<string,IDefensiveWorker> _workers=new IDefensiveWorker[]{
        new RuleWorker("web-triage","ATDF-001","API activity above the lab threshold; validate against baseline.","medium",e=>e.Kind=="api_burst"&&e.Count>=100),
        new RuleWorker("identity-triage","ATDF-005","Identity anomaly reported by sensor; corroboration required.","medium",e=>e.Kind=="identity_anomaly"),
        new RuleWorker("deception-triage","ATDF-011","Synthetic honeytoken access reported; investigate authorization.","high",e=>e.Kind=="honeytoken_used"),
        new RuleWorker("telemetry-verification","ATDF-017","Telemetry gap: missing data is not proof of safety.","medium",e=>e.Kind=="telemetry_gap"),
        new CorrelationWorker()
    }.ToDictionary(w=>w.Name,StringComparer.Ordinal);
    internal static SecurityEvent[] Signals(IEnumerable<SecurityEvent> evidence)=>evidence.Where(x=>x.Kind is "api_burst" or "identity_anomaly" or "honeytoken_used" or "runtime_anomaly" or "cloud_permission_change").ToArray();
    public Assessment Investigate(SecurityEvent[] events, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var evidence=Array.AsReadOnly(events.ToArray());
        var plan=_planner.Plan(evidence);
        if(plan.Length>DefensePlanner.WorkerBudget)throw new InvalidOperationException("Worker budget exceeded.");
        var findings=new List<Finding>();
        var executions=new List<AgentExecution>();
        var validIds=evidence.Select(e=>e.EventId).ToHashSet(StringComparer.Ordinal);
        foreach(var name in plan)
        {
            ct.ThrowIfCancellationRequested();
            if(!_workers.TryGetValue(name,out var worker))throw new InvalidOperationException("Unregistered worker.");
            using var activity=AdfTelemetry.Source.StartActivity("worker.run");
            activity?.SetTag("worker",name);
            var result=worker.Run(evidence,ct);
            AdfTelemetry.WorkerRuns.Add(1,new KeyValuePair<string,object?>("worker",name));
            ct.ThrowIfCancellationRequested();
            if(result.Any(f=>f.EvidenceIds.Length==0||f.EvidenceIds.Any(id=>!validIds.Contains(id))))
                throw new InvalidOperationException("Worker provided ungrounded findings.");
            findings.AddRange(result);
            executions.Add(new(name,"completed",result.SelectMany(f=>f.EvidenceIds).Distinct().ToArray(),result.Select(f=>f.RuleId).ToArray()));
        }
        var signals=Signals(evidence);
        // Lab heuristic, deliberately not a maliciousness probability.
        int score=Math.Min(10,signals.Select(x=>x.Domain).Distinct().Count()*2);
        bool gap=events.Any(x=>x.Kind=="telemetry_gap");
        bool severe=findings.Any(x=>x.Severity=="high");
        return new(score,severe?"corroboration_required":findings.Count>0?"low":"unknown",
            "unknown",gap?"incomplete":"unknown",findings.ToArray(),
            new(plan,DefensePlanner.WorkerBudget,"deterministic-workers",executions.ToArray()));
    }
}
