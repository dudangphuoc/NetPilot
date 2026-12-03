namespace Copilot.Modules.Tasks.Jira.Persistence;

public sealed record JiraConnectionView(Guid Id, string Name, string BaseUrl, string Jql, string StoryPointField, string IssueType,
    string Cron, string Timezone, bool Enabled, DateTimeOffset? Cursor, DateTimeOffset? NextRunAt, DateTimeOffset? RunRequestedAt, Guid? LastRunId,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, Guid GlobalConnectionId, string GlobalName);
