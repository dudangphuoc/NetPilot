namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraProjectLinkRow(Guid ConnectionId, string JiraProjectKey);
