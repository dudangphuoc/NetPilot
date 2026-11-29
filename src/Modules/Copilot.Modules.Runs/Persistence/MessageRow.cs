namespace Copilot.Modules.Runs.Persistence;

public sealed record MessageRow(Guid Id, Guid ThreadId, Guid? ParentId, string Role, string Text, string? RunId, DateTimeOffset CreatedAt);
