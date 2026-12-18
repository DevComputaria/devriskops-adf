using System.Text.Json;

namespace Adf.Core;
public static class AdvisoryBinding
{
    public static string For(CaseSnapshot c)=>Hashing.Sha(JsonSerializer.Serialize(new{evidence=EvidenceBinding.For(c),c.Assessment,c.Context}));
}
public interface IAdvisoryProvider
{
    Task<Advisory> AdviseAsync(CaseSnapshot c,CancellationToken ct);
}
public sealed class DisabledAdvisor(TimeProvider clock):IAdvisoryProvider
{
    public Task<Advisory> AdviseAsync(CaseSnapshot c,CancellationToken ct)=>
        Task.FromResult(new Advisory(AdvisoryBinding.For(c),"disabled","insufficient_evidence",Array.Empty<string>(),clock.GetUtcNow()));
}
public sealed class StructuredAdvisor(BoundedJsonClient client,ConnectorEndpoint endpoint,string model,TimeProvider clock):IAdvisoryProvider
{
    public async Task<Advisory> AdviseAsync(CaseSnapshot c,CancellationToken ct)
    {
        using var span=AdfTelemetry.Source.StartActivity("advisor.recommend");
        string binding=AdvisoryBinding.For(c);
        Advisory Unknown()=>new(binding,"unavailable","insufficient_evidence",Array.Empty<string>(),clock.GetUtcNow());
        if(c.Assessment is null)return Unknown();
        var ruleIds=c.Assessment.Findings.Select(f=>f.RuleId).Distinct().Order().ToArray();
        // Intentionally send no event IDs, log content, asset names, correlation IDs, IPs or secrets.
        var summary=JsonSerializer.Serialize(new{ruleIds,telemetry=c.Assessment.TelemetryConfidence,context=c.Context?.Coverage??"unknown"});
        try
        {
            using var result=await client.ReadAsync(endpoint,HttpMethod.Post,"/v1/chat/completions","Bearer",new{
                model,messages=new[]{
                    new{role="system",content="Recommend investigation only. Return JSON with exactly recommendation (investigate, review, or insufficient_evidence), and ruleIds drawn from input. Never propose an action or tools."},
                    new{role="user",content=summary}
                },response_format=new{type="json_object"},max_completion_tokens=256
            },ct);
            var content=result.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
            if(content is null || content.Length>4096)return Unknown();
            using var parsed=JsonDocument.Parse(content,new JsonDocumentOptions{MaxDepth=8});
            var root=parsed.RootElement;
            var keys=root.EnumerateObject().Select(p=>p.Name).ToArray();
            if(keys.Length!=2 || keys.Distinct().Count()!=2 || !keys.Contains("recommendation") || !keys.Contains("ruleIds"))return Unknown();
            var rec=root.GetProperty("recommendation").GetString();
            var selected=root.GetProperty("ruleIds").EnumerateArray().Select(x=>x.GetString()).ToArray();
            if(rec is not ("investigate" or "review" or "insufficient_evidence") || selected.Length>ruleIds.Length ||
                selected.Any(id=>id is null || !ruleIds.Contains(id)) || selected.Distinct().Count()!=selected.Length ||
                (rec!="insufficient_evidence" && selected.Length==0))return Unknown();
            return new(binding,"available",rec,selected.Select(x=>x!).ToArray(),clock.GetUtcNow());
        }
        catch(Exception e) when(e is HttpRequestException or OperationCanceledException or JsonException or
            InvalidOperationException or InvalidDataException or KeyNotFoundException or IndexOutOfRangeException or IOException)
        {ct.ThrowIfCancellationRequested();return Unknown();}
    }
}
