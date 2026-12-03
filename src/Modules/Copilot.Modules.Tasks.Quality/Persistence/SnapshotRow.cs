namespace Copilot.Modules.Tasks.Quality.Persistence;

public sealed record SnapshotRow(Guid PersonId, DateOnly Month, string Metric, decimal Value, int Sample, DateTimeOffset ComputedAt);
