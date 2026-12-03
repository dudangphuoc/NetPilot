namespace Copilot.Modules.Tasks.Extensibility;

public sealed record TaskMetricValue(string Metric, Guid PersonId, DateOnly Month, decimal Value, string Unit)
{
    public int Sample { get; init; } = 1;
}
