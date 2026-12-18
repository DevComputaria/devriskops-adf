using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Adf.Core;

// URI and credentials are operator configuration, never supplied by event/model input.
public sealed record ConnectorEndpoint(Uri Base, string? Secret, bool Fixture)
{
    public static ConnectorEndpoint Create(string address,string? secret,bool fixture)
    {
        if(!Uri.TryCreate(address,UriKind.Absolute,out var uri)||!string.IsNullOrEmpty(uri.UserInfo)||
            !string.IsNullOrEmpty(uri.Query)||!string.IsNullOrEmpty(uri.Fragment)||uri.AbsolutePath!="/")
            throw new InvalidOperationException("Connector requires an origin URL with no path, query or user info.");
        bool local=uri.Host is "localhost" or "127.0.0.1" or "fixture";
        if(fixture ? !local || uri.Scheme!="http" : uri.Scheme!="https" || string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException("Fixture origins must be local HTTP; real origins require HTTPS and a scoped secret.");
        return new(uri,secret,fixture);
    }
}
public sealed class BoundedJsonClient(HttpClient http)
{
    public const int MaxBytes=65536;
    public async Task<JsonDocument> ReadAsync(ConnectorEndpoint endpoint,HttpMethod method,string path,
        string authScheme,object? body,CancellationToken ct)
    {
        using var budget=CancellationTokenSource.CreateLinkedTokenSource(ct);
        budget.CancelAfter(TimeSpan.FromSeconds(3));
        using var request=new HttpRequestMessage(method,new Uri(endpoint.Base,path));
        if(!string.IsNullOrEmpty(endpoint.Secret))request.Headers.Authorization=new AuthenticationHeaderValue(authScheme,endpoint.Secret);
        if(body is not null)
        {
            var payload=JsonSerializer.SerializeToUtf8Bytes(body,new JsonSerializerOptions(JsonSerializerDefaults.Web));
            if(payload.Length>8192)throw new InvalidDataException("Request too large.");
            request.Content=new ByteArrayContent(payload);
            request.Content.Headers.ContentType=new MediaTypeHeaderValue("application/json");
        }
        using var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,budget.Token);
        response.EnsureSuccessStatusCode();
        if(response.Content.Headers.ContentLength>MaxBytes)throw new InvalidDataException("Response too large.");
        await using var stream=await response.Content.ReadAsStreamAsync(budget.Token);
        using var buffer=new MemoryStream();
        var chunk=new byte[4096];
        int read;
        while((read=await stream.ReadAsync(chunk.AsMemory(),budget.Token))>0)
        {
            if(buffer.Length+read>MaxBytes)throw new InvalidDataException("Response too large.");
            buffer.Write(chunk,0,read);
        }
        return JsonDocument.Parse(buffer.ToArray(),new JsonDocumentOptions{MaxDepth=24});
    }
}
public interface IReadOnlyContextSource
{
    string Name { get; }
    Task<SourceObservation> ReadAsync(CaseSnapshot c,CancellationToken ct);
}
public sealed class DisabledContextSource(string name):IReadOnlyContextSource
{
    public string Name=>name;
    public Task<SourceObservation> ReadAsync(CaseSnapshot c,CancellationToken ct)=>Task.FromResult(new SourceObservation(Name,"disabled"));
}
public sealed class WazuhContext(BoundedJsonClient client,ConnectorEndpoint endpoint):IReadOnlyContextSource
{
    public string Name=>"wazuh";
    public async Task<SourceObservation> ReadAsync(CaseSnapshot c,CancellationToken ct)
    {
        using var json=await client.ReadAsync(endpoint,HttpMethod.Get,
            "/agents?name="+Uri.EscapeDataString(c.AssetId)+"&select=name,status&limit=2","Bearer",null,ct);
        var root=json.RootElement;
        if(root.GetProperty("error").GetInt32()!=0)throw new InvalidDataException("Wazuh API error.");
        var items=root.GetProperty("data").GetProperty("affected_items").EnumerateArray()
            .Where(e=>e.GetProperty("name").GetString()==c.AssetId).ToArray();
        if(items.Length!=1)return new(Name,items.Length==0?"not_found":"ambiguous");
        var status=items[0].GetProperty("status").GetString();
        return status is "active" or "disconnected" or "never_connected" or "pending"
            ?new(Name,"available",status):new(Name,"unavailable");
    }
}
public sealed class ElasticContext:IReadOnlyContextSource
{
    private readonly BoundedJsonClient _client;
    private readonly ConnectorEndpoint _endpoint;
    private readonly string _index;
    public ElasticContext(BoundedJsonClient client,ConnectorEndpoint endpoint,string index)
    {
        if(!Regex.IsMatch(index,"^[a-z0-9][a-z0-9_-]{0,63}$",RegexOptions.CultureInvariant))
            throw new InvalidOperationException("Use a fixed, explicit normalized Elasticsearch index or alias.");
        _client=client;_endpoint=endpoint;_index=index;
    }
    public string Name=>"elastic";
    public async Task<SourceObservation> ReadAsync(CaseSnapshot c,CancellationToken ct)
    {
        var end=c.Events.Max(e=>e.OccurredAt);
        var start=end.AddMinutes(-10);
        // Fixed query shape against the normalized index; no raw log bodies or user-supplied DSL.
        var filters=new object[]{
            new{term=new Dictionary<string,object>{{"assetId.keyword",c.AssetId}}},
            new{term=new Dictionary<string,object>{{"correlationId.keyword",c.CorrelationId}}},
            new{range=new Dictionary<string,object>{{"occurredAt",new{gte=start,lte=end}}}}
        };
        using var json=await _client.ReadAsync(_endpoint,HttpMethod.Post,"/"+_index+"/_search","ApiKey",
            new {size=0,track_total_hits=1000,query=new {@bool=new {filter=filters}}},ct);
        var root=json.RootElement;
        if(root.GetProperty("timed_out").GetBoolean() || root.GetProperty("_shards").GetProperty("failed").GetInt32()!=0)
            return new(Name,"unavailable");
        var total=root.GetProperty("hits").GetProperty("total");
        var count=total.GetProperty("value").GetInt32();
        var relation=total.GetProperty("relation").GetString();
        if(count<0 || count>1000 || relation is not ("eq" or "gte"))throw new InvalidDataException("Bad search count.");
        return new(Name,"available",relation=="eq"?"exact":"lower_bound",count);
    }
}
public sealed class TeaContext(BoundedJsonClient client,ConnectorEndpoint endpoint):IReadOnlyContextSource
{
    public string Name=>"tea";
    public async Task<SourceObservation> ReadAsync(CaseSnapshot c,CancellationToken ct)
    {
        using var json=await client.ReadAsync(endpoint,HttpMethod.Get,"/v1/assets/"+Uri.EscapeDataString(c.AssetId),"Bearer",null,ct);
        var root=json.RootElement;
        if(root.GetProperty("assetId").GetString()!=c.AssetId)throw new InvalidDataException("Asset mismatch.");
        var impact=root.GetProperty("criticality").GetString();
        return impact is "low" or "medium" or "high" or "critical" ?new(Name,"available",impact):new(Name,"unavailable");
    }
}
public sealed class ContextCollector(IEnumerable<IReadOnlyContextSource> sources,TimeProvider clock)
{
    private readonly IReadOnlyContextSource[] _sources=sources.ToArray();
    public async Task<ContextSnapshot> CollectAsync(CaseSnapshot c,CancellationToken ct)
    {
        using var activity=AdfTelemetry.Source.StartActivity("context.collect");
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(5));
        async Task<SourceObservation> Collect(IReadOnlyContextSource source)
        {
            using var span=AdfTelemetry.Source.StartActivity("context.source");
            span?.SetTag("source",source.Name);
            SourceObservation result;
            try{result=await source.ReadAsync(c,deadline.Token);}
            catch(Exception e) when(e is HttpRequestException or OperationCanceledException or JsonException or
                InvalidOperationException or InvalidDataException or KeyNotFoundException or FormatException or IOException)
            {result=new(source.Name,"unavailable");}
            span?.SetTag("status",result.Status);
            AdfTelemetry.ContextReads.Add(1,new KeyValuePair<string,object?>("source",source.Name),new KeyValuePair<string,object?>("status",result.Status));
            return result;
        }
        var observations=await Task.WhenAll(_sources.Select(Collect));
        ct.ThrowIfCancellationRequested();
        return new(EvidenceBinding.For(c),clock.GetUtcNow(),observations);
    }
}
