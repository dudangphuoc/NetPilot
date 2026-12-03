namespace Copilot.Modules.Tasks.Reports.Persistence;

public sealed record SnapshotRow(Guid Id, Guid? ProjectId, Guid? OwnerUserId, string LayoutKey, DateOnly PeriodStart, DateOnly PeriodEnd,
    DateTimeOffset? PublishedAt, DateTimeOffset CreatedAt);
