namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed record JiraClaim(Guid WorkspaceId, Guid ConnectionId, Guid Lease, Guid RunId, DateTimeOffset StartedAt);
