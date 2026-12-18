using System.Text.Json;
namespace Adf.Core;

public sealed record ScaleState(string Uid,string ResourceVersion,int Desired,int Running);
public interface ILiveActuator
{
    string Scope { get; }
    string Uid { get; }
    ScaleState Read();
    ScaleState Set(ScaleState expected,int replicas);
}
// Actual Kubernetes Scale subresource; no arbitrary path, shell, deployment selection or model tool.
public sealed class KubernetesScaleActuator(BoundedJsonClient client,Func<string> token,string uid):ILiveActuator
{
    public const string Namespace="adf-lab";
    public const string Deployment="adf-quarantine-target";
    public string Uid=>uid;
    public string Scope=>$"kubernetes/{Namespace}/{Deployment}/{Uid}";
    private const string Path="/apis/apps/v1/namespaces/adf-lab/deployments/adf-quarantine-target/scale";
    private ConnectorEndpoint Endpoint()=>ConnectorEndpoint.Create("https://kubernetes.default.svc/",token(),false);
    public ScaleState Read()=>Request(HttpMethod.Get,null);
    public ScaleState Set(ScaleState expected,int replicas)
    {
        if(expected.Uid!=Uid || replicas is <0 or >10)throw new InvalidOperationException("Target or replica limit mismatch.");
        return Request(HttpMethod.Put,new{apiVersion="autoscaling/v1",kind="Scale",metadata=new{
            name=Deployment,@namespace=Namespace,uid=Uid,resourceVersion=expected.ResourceVersion},spec=new{replicas}});
    }
    private ScaleState Request(HttpMethod method,object? body)
    {
        using var json=client.ReadAsync(Endpoint(),method,Path,"Bearer",body,CancellationToken.None).GetAwaiter().GetResult();
        var root=json.RootElement;
        var metadata=root.GetProperty("metadata");
        var returnedUid=metadata.GetProperty("uid").GetString();
        var rv=metadata.GetProperty("resourceVersion").GetString();
        if(returnedUid!=Uid || string.IsNullOrWhiteSpace(rv))throw new InvalidDataException("Kubernetes target identity mismatch.");
        // autoscaling/v1 ScaleSpec.replicas is omitempty: a present empty spec means zero.
        var spec=root.GetProperty("spec");
        int desired=spec.TryGetProperty("replicas",out var replicas)?replicas.GetInt32():0;
        int running=root.GetProperty("status").GetProperty("replicas").GetInt32();
        if(desired is <0 or >10 || running<0)throw new InvalidDataException("Replica count outside lab limits.");
        return new(Uid,rv,desired,running);
    }
}
public sealed class KubernetesLabPolicy(IPolicy simulation,ILiveActuator actuator):IPolicy
{
    public const string Version="kube-lab-v1";
    public PolicyDecision Evaluate(Proposal p,Approval a,DateTimeOffset now)
    {
        if(p.Mode=="simulate")return simulation.Evaluate(p,a,now);
        bool valid=p.Mode=="kubernetes-lab" && p.Target=="lab-api" && p.Action=="scale-to-zero" &&
            p.Scope==actuator.Scope && p.PolicyVersion==Version && p.TtlSeconds is >=30 and <=300 &&
            p.ExpiresAt>now && a.ProposalId==p.Id && a.Binding==p.Binding &&
            p.RequestedBy=="analyst" && a.Actor=="reviewer" && a.ApprovedAt<=now && a.ApprovedAt<p.ExpiresAt;
        return new(valid,valid?"explicit lab scope and reviewer approved":"live policy denied",Version,now);
    }
}
