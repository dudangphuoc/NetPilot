namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraSyncStateRow(bool Requested, bool Locked, string? Status, DateTimeOffset? StartedAt, DateTimeOffset? FinishedAt, string Error,
    int Count);
