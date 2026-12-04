namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraProjectConnectionRow(Guid Id, Guid? GlobalConnectionId, string JiraProjectKey, string SyncScope);
