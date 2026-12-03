namespace Copilot.Modules.Tasks.Persistence;

public sealed record BotJobClaimRow(Guid Id, Guid WorkspaceId, Guid ProjectId, string Kind, string Cron, string Timezone);
