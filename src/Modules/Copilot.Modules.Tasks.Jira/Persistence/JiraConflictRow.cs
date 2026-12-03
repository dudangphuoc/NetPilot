namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraConflictRow(Guid ItemId, string JiraKey, string Conflict, DateTimeOffset SyncedAt);
