namespace Copilot.Modules.Tasks.GitHub.Merge;

public sealed record TaskPrMerged(Guid PrId, string Method, string MergeSha, string MergedBy, DateTimeOffset MergedAt);
