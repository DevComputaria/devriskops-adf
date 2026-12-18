using Adf.Core;

internal static class ContextConfiguration
{
    public static void AddContextServices(this IServiceCollection services)
    {
        services.AddSingleton(_=>new BoundedJsonClient(new HttpClient(new HttpClientHandler{
            AllowAutoRedirect=false,UseCookies=false
        }){Timeout=TimeSpan.FromSeconds(4)}));
        services.AddSingleton(sp=>{
            var client=sp.GetRequiredService<BoundedJsonClient>();
            var clock=sp.GetRequiredService<TimeProvider>();
            string mode=Environment.GetEnvironmentVariable("ADF_CONTEXT_MODE")??"disabled";
            if(mode is not ("disabled" or "fixture" or "read-only"))throw new InvalidOperationException("Invalid context mode.");
            if(mode=="read-only" && Environment.GetEnvironmentVariable("ADF_ALLOW_REAL_CONNECTORS")!="true")
                throw new InvalidOperationException("Read-only external connectors require explicit opt-in and review.");
            bool fixture=mode=="fixture";
            ConnectorEndpoint? Endpoint(string provider)
            {
                if(mode=="disabled")return null;
                var url=fixture?(Environment.GetEnvironmentVariable("ADF_FIXTURE_URL")??"http://fixture:8090/"):
                    Environment.GetEnvironmentVariable("ADF_"+provider+"_URL");
                if(string.IsNullOrWhiteSpace(url))return null;
                return ConnectorEndpoint.Create(url,fixture?null:Environment.GetEnvironmentVariable("ADF_"+provider+"_SECRET"),fixture);
            }
            var wazuh=Endpoint("WAZUH");var elastic=Endpoint("ELASTIC");var tea=Endpoint("TEA");
            IReadOnlyContextSource[] sources={
                wazuh is null?new DisabledContextSource("wazuh"):new WazuhContext(client,wazuh),
                elastic is null?new DisabledContextSource("elastic"):new ElasticContext(client,elastic,Environment.GetEnvironmentVariable("ADF_ELASTIC_INDEX")??"adf-normalized"),
                tea is null?new DisabledContextSource("tea"):new TeaContext(client,tea)
            };
            return new ContextCollector(sources,clock);
        });
        services.AddSingleton<IAdvisoryProvider>(sp=>{
            var mode=Environment.GetEnvironmentVariable("ADF_ADVISOR_MODE")??"disabled";
            var clock=sp.GetRequiredService<TimeProvider>();
            if(mode=="disabled")return new DisabledAdvisor(clock);
            if(mode is not ("fixture" or "external"))throw new InvalidOperationException("Invalid advisor mode.");
            bool fixture=mode=="fixture";
            if(!fixture && Environment.GetEnvironmentVariable("ADF_ALLOW_MODEL_EGRESS")!="true")
                throw new InvalidOperationException("External model egress requires explicit opt-in.");
            var url=fixture?(Environment.GetEnvironmentVariable("ADF_FIXTURE_URL")??"http://fixture:8090/"):
                Environment.GetEnvironmentVariable("ADF_ADVISOR_URL")??throw new InvalidOperationException("Set ADF_ADVISOR_URL.");
            var model=fixture?"fixture-model":Environment.GetEnvironmentVariable("ADF_ADVISOR_MODEL")??throw new InvalidOperationException("Set ADF_ADVISOR_MODEL.");
            return new StructuredAdvisor(sp.GetRequiredService<BoundedJsonClient>(),
                ConnectorEndpoint.Create(url,fixture?null:Environment.GetEnvironmentVariable("ADF_ADVISOR_SECRET"),fixture),model,clock);
        });
    }
}
