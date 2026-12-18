using System.Diagnostics;
using System.Diagnostics.Metrics;
namespace Adf.Core;
public static class AdfTelemetry
{
    public const string Name="DevRiskOps.Adf";
    public static readonly ActivitySource Source=new(Name);
    public static readonly Meter Meter=new(Name);
    public static readonly Counter<long> ContextReads=Meter.CreateCounter<long>("adf.context.reads");
    public static readonly Counter<long> WorkerRuns=Meter.CreateCounter<long>("adf.worker.runs");
}
