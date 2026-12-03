namespace Copilot.Modules.Tasks.Quality.Snapshots;

public sealed record TaskQualityComputed(DateOnly Month, int Snapshots, int People, DateTimeOffset ComputedAt);
