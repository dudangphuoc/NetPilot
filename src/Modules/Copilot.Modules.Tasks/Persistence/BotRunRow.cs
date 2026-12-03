namespace Copilot.Modules.Tasks.Persistence;

public sealed record BotRunRow(Guid Id, Guid ProjectId, Guid? JobId, string Kind, string Trigger, string Status, string? RunId, Guid? MessageId, string? Error,
    Guid? StartedBy, DateTimeOffset CreatedAt);
