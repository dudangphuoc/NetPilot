namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraItemLinkRow(Guid ConnectionId, string ConnectionName, string BaseUrl, string JiraId, string JiraKey, string JiraStatus,
    string JiraStatusCategory, DateTimeOffset? JiraStatusAt, DateTimeOffset SyncedAt);
