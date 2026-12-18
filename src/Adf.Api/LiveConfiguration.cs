using Adf.Core;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

internal static class LiveConfiguration
{
    internal static bool AddLiveServices(this IServiceCollection services)
    {
        var mode=Environment.GetEnvironmentVariable("ADF_ACTION_MODE")??"disabled";
        if(mode=="disabled")return false;
        if(mode!="kubernetes-lab")throw new InvalidOperationException("Unknown action mode.");
        var uid=Environment.GetEnvironmentVariable("ADF_KUBE_TARGET_UID");
        if(uid is null || !Guid.TryParseExact(uid,"D",out _))throw new InvalidOperationException("Explicit Kubernetes target UID required.");
        const string directory="/var/run/secrets/kubernetes.io/serviceaccount/";
        if(!File.Exists(directory+"token") || !File.Exists(directory+"ca.crt"))
            throw new InvalidOperationException("Projected Kubernetes service account credentials required.");
        services.AddSingleton<ILiveActuator>(_=>{
            var ca=X509CertificateLoader.LoadCertificateFromFile(directory+"ca.crt");
            var handler=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseProxy=false};
            handler.ServerCertificateCustomValidationCallback=(_,cert,_,errors)=>{
                if(cert is null || (errors & (SslPolicyErrors.RemoteCertificateNameMismatch|SslPolicyErrors.RemoteCertificateNotAvailable))!=0)return false;
                using var chain=new X509Chain();
                chain.ChainPolicy.TrustMode=X509ChainTrustMode.CustomRootTrust;
                chain.ChainPolicy.CustomTrustStore.Add(ca);
                chain.ChainPolicy.RevocationMode=X509RevocationMode.NoCheck;
                return chain.Build(cert);
            };
            return new KubernetesScaleActuator(new BoundedJsonClient(new HttpClient(handler)),()=>File.ReadAllText(directory+"token").Trim(),uid);
        });
        services.AddHostedService<ExpiryWorker>();
        return true;
    }
}
internal sealed class ExpiryWorker(DefenseEngine engine,ILogger<ExpiryWorker> log):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer=new PeriodicTimer(TimeSpan.FromSeconds(2));
        while(await timer.WaitForNextTickAsync(stoppingToken))
        {
            try{engine.RollbackExpired();}
            catch(Exception e){log.LogError("Lab expiry rollback requires attention ({ErrorType})",e.GetType().Name);}
        }
    }
}
