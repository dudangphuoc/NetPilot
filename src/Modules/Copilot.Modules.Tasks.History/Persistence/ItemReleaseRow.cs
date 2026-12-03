namespace Copilot.Modules.Tasks.History.Persistence;

public sealed record ItemReleaseRow(Guid Id, Guid? ProjectId, string Version, int Revision, string Status, string Title, DateTimeOffset? PublishedAt,
    DateTimeOffset UpdatedAt);
