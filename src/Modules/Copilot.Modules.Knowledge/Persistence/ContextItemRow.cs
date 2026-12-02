namespace Copilot.Modules.Knowledge.Persistence;

public sealed record ContextItemRow(Guid Id, Guid PackId, string Path, string Kind, bool KindManual, string Title, string Summary, bool SummaryManual,
    string SummarySourceSha256, string Content, string ContentSha256, int Version, string ExternalVersion, Guid? ConnectorId, string EmbedStatus, string EmbedError,
    DateTimeOffset? LastUsedAt, bool Stale, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
