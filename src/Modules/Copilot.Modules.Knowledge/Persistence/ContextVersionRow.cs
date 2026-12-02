namespace Copilot.Modules.Knowledge.Persistence;

public sealed record ContextVersionRow(int Version, string Kind, string Title, string Summary, string Content, string ContentSha256, Guid CreatedBy,
    DateTimeOffset CreatedAt);
