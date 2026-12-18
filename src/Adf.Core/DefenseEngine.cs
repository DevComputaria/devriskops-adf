namespace Adf.Core;

// All state changes are serialized and committed to the journal before being returned.
// Only the explicitly injected fixed lab actuator may mutate a workload.
public sealed class DefenseEngine(Journal journal, IInvestigator investigator, IPolicy policy, TimeProvider clock, ILiveActuator? live = null)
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
                :Save(active with {Stage="observed",Events=active.Events.Append(e).ToArray(),Assessment=null,Context=null,Advisory=null});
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
            var assessment=investigator.Investigate(c.Events,budget.Token);
            var impact=c.Context?.Sources.FirstOrDefault(s=>s.Source=="tea"&&s.Status=="available")?.Category;
            if(impact is "low" or "medium" or "high" or "critical")assessment=assessment with {BusinessImpact=impact};
            return Save(c with {Stage="investigated",Assessment=assessment,Advisory=null});
        }
    }
    public CaseSnapshot AttachContext(string id,ContextSnapshot context)
    {
        lock(_gate)
        {
            var c=Find(id);
            if(c.Stage is not ("observed" or "investigated") || context.EvidenceBinding!=EvidenceBinding.For(c))
                throw new InvalidOperationException("Stale context or closed stage.");
            // A changed context invalidates the earlier assessment and advisory.
            return Save(c with {Stage="observed",Context=context,Assessment=null,Advisory=null});
        }
    }
    public CaseSnapshot AttachAdvisory(string id,Advisory advisory)
    {
        lock(_gate)
        {
            var c=Find(id);
            if(c.Stage!="investigated" || c.Assessment is null || advisory.EvidenceBinding!=AdvisoryBinding.For(c) ||
                advisory.RuleIds.Any(id=>!c.Assessment.Findings.Any(f=>f.RuleId==id)))
                throw new InvalidOperationException("Stale or ungrounded advisory.");
            return Save(c with {Advisory=advisory});
        }
    }
    public CaseSnapshot Propose(string id,int ttlSeconds,string actor,string mode="simulate")
    {
        lock(_gate)
        {
            var c=Find(id);
            if(actor!="analyst" || c.Stage!="investigated" || c.Assessment is null ||
                !c.Assessment.Findings.Any(f=>f.Severity=="high") || c.Assessment.TelemetryConfidence=="incomplete")
                throw new InvalidOperationException("No eligible finding or incomplete telemetry.");
            if(ttlSeconds is <5 or >300)throw new ArgumentException("TTL must be 5–300 seconds.");
            bool actual=mode=="kubernetes-lab";
            if(mode!="simulate" && (!actual || live is null || c.AssetId!="lab-api" || ttlSeconds<30))
                throw new InvalidOperationException("Live lab action not enabled or outside approved scope.");
            if(actual && journal.All().Any(x=>x.LiveAction is {State:not ("rolled-back" or "not-applied")}))
                throw new InvalidOperationException("Existing live action requires resolution.");
            var p=new Proposal(Guid.NewGuid().ToString("N"),c.Id,c.AssetId,actual?"scale-to-zero":"temporary-containment",mode,
                actual?KubernetesLabPolicy.Version:LabPolicy.Version,actor,Now.AddMinutes(10),ttlSeconds,actual?live!.Scope:null);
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
            if(c.Proposal?.Mode!="simulate")throw new InvalidOperationException("Use the live endpoint for explicit live proposals.");
            if(c.Simulation is not null)return c; // idempotent replay
            if(c.Stage!="authorized" || c.Proposal is null || c.Approval is null)throw new InvalidOperationException("Approval required.");
            var decision=policy.Evaluate(c.Proposal,c.Approval,Now);
            if(!decision.Allowed)return Save(c with {Stage="denied",Decision=decision});
            var simulation=new Simulation(c.Proposal.Id,c.Proposal.Target,Now,Now.AddSeconds(c.Proposal.TtlSeconds),
                "dry-run-only",c.Proposal.Binding);
            return Save(c with {Stage="simulated",Decision=decision,Simulation=simulation});
        }
    }
    public CaseSnapshot ExecuteLive(string id,string proposalId,string actor)
    {
        lock(_gate)
        {
            var c=Find(id);
            if(live is null || actor!="reviewer" || c.Proposal is null || c.Proposal.Id!=proposalId ||
                c.Proposal.Mode!="kubernetes-lab" || c.Proposal.Scope!=live.Scope)
                throw new InvalidOperationException("Live target or mode not authorized.");
            if(c.LiveAction is not null)return c; // never retry an ambiguous mutation
            if(c.Stage!="authorized" || c.Approval is null)throw new InvalidOperationException("Approval required.");
            if(journal.All().Any(x=>x.Id!=id && x.LiveAction is {State:not ("rolled-back" or "not-applied")}))
                throw new InvalidOperationException("Live target already has an unresolved action.");
            var decision=policy.Evaluate(c.Proposal,c.Approval,Now);
            if(!decision.Allowed)return Save(c with {Stage="denied",Decision=decision});
            ScaleState before;
            try{before=live.Read();}
            catch(Exception ex) when(IsExternalError(ex)){return Save(c with{Stage="denied",Decision=new(false,"live preflight failed",KubernetesLabPolicy.Version,Now)});}
            if(before.Uid!=live.Uid || before.Desired is <1 or >10)return Save(c with{Stage="denied",Decision=new(false,"invalid or already stopped target",KubernetesLabPolicy.Version,Now)});
            // Persist intent, prior replica count and scope BEFORE any remote mutation.
            var action=new LiveAction(live.Scope,before.Uid,before.Desired,before.Desired,before.Running,"prepared",Now.AddSeconds(c.Proposal.TtlSeconds),actor,Now);
            c=Save(c with{Stage="live-prepared",Decision=decision,LiveAction=action});
            try
            {
                var after=live.Set(before,0);
                var state=after.Uid==before.Uid && after.Desired==0?"applied":"uncertain";
                return Save(c with{Stage="live-"+state,LiveAction=action with{State=state,ObservedReplicas=after.Desired,ObservedRunningReplicas=after.Running,UpdatedAt=Now}});
            }
            catch(Exception ex) when(IsExternalError(ex))
            {return Save(c with{Stage="live-uncertain",LiveAction=action with{State="uncertain",UpdatedAt=Now}});}
        }
    }
    public CaseSnapshot VerifyLive(string id)
    {
        lock(_gate)
        {
            var c=Find(id);var a=c.LiveAction;
            if(live is null || a is null || a.Scope!=live.Scope || a.State is not ("applied" or "verified" or "rolled-back"))
                throw new InvalidOperationException("No confirmed live action to verify.");
            try
            {
                var observed=live.Read();
                var expected=a.State=="rolled-back"?a.OriginalReplicas:0;
                bool ok=observed.Uid==a.Uid && observed.Desired==expected && observed.Running==expected;
                var state=a.State=="rolled-back"?"rolled-back":ok?"verified":"applied";
                return Save(c with{Stage="live-"+state,LiveAction=a with{State=state,ObservedReplicas=observed.Desired,ObservedRunningReplicas=observed.Running,UpdatedAt=Now},
                    Verification=new(ok?"live-replica-count-verified":"live-verification-pending-or-drift","independent Kubernetes Scale GET (replicas, not application health)",Now)});
            }
            catch(Exception ex) when(IsExternalError(ex)){return Save(c with{Verification=new("live-verification-unavailable","Kubernetes Scale GET failed",Now)});}
        }
    }
    public CaseSnapshot RollbackLive(string id,string actor)
    {
        lock(_gate)
        {
            var c=Find(id);var a=c.LiveAction;
            if(live is null || a is null || a.Scope!=live.Scope || actor is not ("reviewer" or "expiry-controller"))
                throw new InvalidOperationException("Rollback scope or actor invalid.");
            if(actor=="expiry-controller" && Now<a.DeadlineAt)throw new InvalidOperationException("Action has not expired.");
            if(a.State=="rolled-back")return c;
            if(a.State is not ("applied" or "verified"))throw new InvalidOperationException("Uncertain action requires operator reconciliation; no blind retry.");
            try
            {
                var before=live.Read();
                if(before.Uid!=a.Uid || before.Desired!=0)throw new InvalidOperationException("Live target drift; manual recovery required.");
                c=Save(c with{Stage="live-rollback-prepared",LiveAction=a with{State="rollback-prepared",LastActor=actor,UpdatedAt=Now}});
                var after=live.Set(before,a.OriginalReplicas);
                var state=after.Uid==a.Uid && after.Desired==a.OriginalReplicas?"rolled-back":"uncertain";
                return Save(c with{Stage="live-"+state,LiveAction=a with{State=state,ObservedReplicas=after.Desired,ObservedRunningReplicas=after.Running,LastActor=actor,UpdatedAt=Now},Verification=null});
            }
            catch(Exception ex) when(IsExternalError(ex))
            {return Save(c with{Stage="live-uncertain",LiveAction=a with{State="uncertain",LastActor=actor,UpdatedAt=Now}});}
        }
    }
    public void RollbackExpired()
    {
        if(live is null)return;
        foreach(var c in List().Where(x=>x.LiveAction is {State:"applied" or "verified"} a && a.DeadlineAt<=Now))
        {
            try{RollbackLive(c.Id,"expiry-controller");}
            catch(InvalidOperationException){/* stage changed under a concurrent reviewer */}
        }
    }
    private static bool IsExternalError(Exception ex)=>ex is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException or KeyNotFoundException or InvalidDataException or IOException or FormatException;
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
