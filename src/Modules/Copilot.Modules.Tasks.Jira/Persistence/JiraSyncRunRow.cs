namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraSyncRunRow(Guid Id, Guid ConnectionId, string Trigger, string Status, int Created, int Updated, int Unchanged, int Failed, string Error,
    DateTimeOffset StartedAt, DateTimeOffset? FinishedAt);
