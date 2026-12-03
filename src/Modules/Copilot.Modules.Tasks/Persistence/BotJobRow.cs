namespace Copilot.Modules.Tasks.Persistence;

public sealed record BotJobRow(Guid Id, Guid ProjectId, string Kind, string Cron, string Timezone, bool Enabled, string Settings, DateTimeOffset? NextRunAt,
    string? LastRunId, DateTimeOffset UpdatedAt);
