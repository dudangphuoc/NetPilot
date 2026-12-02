namespace Copilot.Modules.Knowledge.Persistence;

public sealed record ContextClaimRow(Guid Id, int Version, string Title, string Summary, string Content, DateTimeOffset LockedAt);
