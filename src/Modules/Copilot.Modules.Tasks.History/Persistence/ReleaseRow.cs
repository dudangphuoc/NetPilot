namespace Copilot.Modules.Tasks.History.Persistence;

public sealed record ReleaseRow(Guid Id, Guid? ProjectId, string Version, int Revision, string Status, string Title, string Body, string PrRefs, string ItemRefs,
    string ManualNotes, DateTimeOffset? RangeFrom, DateTimeOffset RangeTo, Guid? CreatedBy, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    Guid? PublishedBy, DateTimeOffset? PublishedAt);
