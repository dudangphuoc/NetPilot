namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraClaimRow(Guid Id, Guid WorkspaceId, DateTimeOffset? RunRequestedAt);
