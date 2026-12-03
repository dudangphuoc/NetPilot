namespace Copilot.Modules.Tasks.Persistence;

public sealed record BotProjectRow(Guid Id, Guid WorkspaceId, string Name, Guid CreatedBy, DateTimeOffset? ClosedAt, Guid? BotUserId, Guid? BotThreadId,
    Guid? BotConnectionId, string? BotModel);
