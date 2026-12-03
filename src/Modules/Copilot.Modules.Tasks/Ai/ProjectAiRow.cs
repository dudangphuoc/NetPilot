namespace Copilot.Modules.Tasks.Ai;

public sealed record ProjectAiRow(Guid Id, Guid WorkspaceId, Guid? BotConnectionId, string? BotModel);
