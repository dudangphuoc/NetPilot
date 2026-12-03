namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraInboxClaimRow(Guid Id, Guid WorkspaceId, Guid ConnectionId, string JiraId, string Event, DateTimeOffset ReceivedAt,
    int Attempts, DateTimeOffset? RemoteUpdated);
