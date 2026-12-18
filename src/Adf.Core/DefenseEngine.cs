namespace Adf.Core;

// All state changes are serialized and committed to the journal before being returned.
// This engine has no capability to mutate firewalls, identities or workloads.
public sealed class DefenseEngine(Journal journal, IInvestigator investigator, IPolicy policy, TimeProvider clock)
{
    private readonly object _gate=new();
    private const int MaxEvents=100;
    private DateTimeOffset Now=>clock.GetUtcNow();
    public CaseSnapshot[] List(){lock(_gate)return journal.All();}
    public CaseSnapshot Get(string id){lock(_gate)return Find(id);}
    private CaseSnapshot Find(string id)=>journal.All().FirstOrDefault(x=>x.Id==id)??throw new KeyNotFoundException("Unknown case.");
    private CaseSnapshot Save(CaseSnapshot c){journal.Append(c);return c;}
    public CaseSnapshot Ingest(SecurityEvent e)
    {
        lock(_gate)
        {
            Input.Check(e,Now);
            var all=journal.All();
            var existing=all.FirstOrDefault(c=>c.Events.Any(x=>x.EventId==e.EventId));
            if(existing is not null)
            {
                if(existing.Events.First(x=>x.EventId==e.EventId)!=e) throw new InvalidOperationException("Event ID already used with different payload.");
                return existing;
            }
            var active=all.FirstOrDefault(c=>c.CorrelationId==e.CorrelationId && c.AssetId==e.AssetId &&
                (c.Stage is "observed" or "investigated") && c.Events.Length<MaxEvents);
            return active is null
                ?Save(new(Guid.NewGuid().ToString("N"),e.CorrelationId,e.AssetId,"observed",new[]{e}))
                :Save(active with {Stage="observed",Events=active.Events.Append(e).ToArray(),Assessment=null});
        }
    }
    public CaseSnapshot Investigate(string id,CancellationToken ct)
    {
        lock(_gate)
        {
            var c=Find(id);
            if(c.Stage is not ("observed" or "investigated"))throw new InvalidOperationException("Investigation stage is closed.");
            using var budget=CancellationTokenSource.CreateLinkedTokenSource(ct);
            budget.CancelAfter(TimeSpan.FromSeconds(5));
            return Save(c with {Stage="investigated", Assessment=investigator.Investigate(c.Events,budget.Token)});
        }
    }
    public CaseSnapshot Propose(string id,int ttlSeconds,string actor)
    {
        lock(_gate)
        {
            var c=Find(id);
            if(actor!="analyst" || c.Stage!="investigated" || c.Assessment is null ||
                !c.Assessment.Findings.Any(f=>f.Severity=="high") || c.Assessment.TelemetryConfidence=="incomplete")
                throw new InvalidOperationException("No eligible finding or incomplete telemetry.");
            if(ttlSeconds is <5 or >300)throw new ArgumentException("TTL must be 5–300 seconds.");
            var p=new Proposal(Guid.NewGuid().ToString("N"),c.Id,c.AssetId,"temporary-containment","simulate",LabPolicy.Version,actor,Now.AddMinutes(10),ttlSeconds);
            return Save(c with { Stage="proposed",Proposal=p });
        }
    }
    public CaseSnapshot Approve(string id,string proposalId,string binding,string actor)
    {
        lock(_gate)
        {
            var c=Find(id);var p=c.Proposal;
            if(c.Stage!="proposed" || p is null || p.Id!=proposalId || p.Binding!=binding)
                throw new InvalidOperationException("Approval does not match the pending proposal.");
            var a=new Approval(proposalId,binding,actor,Now);
            var decision=policy.Evaluate(p,a,Now);
            return Save(c with {Approval=decision.Allowed?a:null,Decision=decision,Stage=decision.Allowed?"authorized":"denied"});
        }
    }
    public CaseSnapshot Execute(string id,string proposalId,string actor)
    {
        lock(_gate)
        {
            var c=Find(id);
            if(actor!="reviewer" || c.Proposal?.Id!=proposalId)throw new InvalidOperationException("Invalid execution request.");
            if(c.Simulation is not null)return c; // idempotent replay
            if(c.Stage!="authorized" || c.Proposal is null || c.Approval is null)throw new InvalidOperationException("Approval required.");
            var decision=policy.Evaluate(c.Proposal,c.Approval,Now);
            if(!decision.Allowed)return Save(c with {Stage="denied",Decision=decision});
            var simulation=new Simulation(c.Proposal.Id,c.Proposal.Target,Now,Now.AddSeconds(c.Proposal.TtlSeconds),
                "dry-run-only",c.Proposal.Binding);
            return Save(c with {Stage="simulated",Decision=decision,Simulation=simulation});
        }
    }
    public CaseSnapshot Verify(string id)
    {
        lock(_gate)
        {
            var c=Find(id);var s=c.Simulation;
            if(c.Stage=="verified")return c;
            if(c.Stage!="simulated" || s is null || c.Proposal is null)throw new InvalidOperationException("No simulation to verify.");
            bool valid=s.Binding==c.Proposal.Binding && s.Target==c.Proposal.Target && s.Result=="dry-run-only" && !s.RolledBack;
            return Save(c with {Stage="verified",Verification=new(valid?"simulation-record-verified":"verification-failed","independent journal consistency check; no external controls changed",Now)});
        }
    }
    public CaseSnapshot Rollback(string id,string actor)
    {
        lock(_gate)
        {
            var c=Find(id);
            if(actor!="reviewer" || c.Simulation is null)throw new InvalidOperationException("No simulation to roll back.");
            if(c.Simulation.RolledBack)return c;
            return Save(c with {Stage="rolled-back",Simulation=c.Simulation with {RolledBack=true},Verification=null});
        }
    }
}
