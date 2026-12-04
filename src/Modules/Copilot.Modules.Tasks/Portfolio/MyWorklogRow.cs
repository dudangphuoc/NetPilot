namespace Copilot.Modules.Tasks.Portfolio;

public sealed record MyWorklogRow(Guid Id, Guid ItemId, Guid ProjectId, string ProjectKey, string ItemKey, string ItemTitle, int Seconds,
    DateTimeOffset StartedAt, string Source, string? Note);
