namespace Copilot.Modules.Tasks.History.Persistence;

public sealed record KnowledgePendingRow(Guid WorkspaceId, Guid? ProjectId, DateTimeOffset Month);
