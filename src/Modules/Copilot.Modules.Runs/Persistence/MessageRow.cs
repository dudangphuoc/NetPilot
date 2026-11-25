namespace Copilot.Modules.Runs.Persistence;

/// <summary>A node of a thread's message tree; Role "user" or "assistant"; RunId set on answers.</summary>
public sealed record MessageRow(Guid Id, Guid ThreadId, Guid? ParentId, string Role, string Text, string? RunId, DateTimeOffset CreatedAt);
