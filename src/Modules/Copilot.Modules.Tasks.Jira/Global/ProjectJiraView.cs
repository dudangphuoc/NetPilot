namespace Copilot.Modules.Tasks.Jira.Global;

public sealed record ProjectJiraView(Guid? ConnectionId, Guid? GlobalConnectionId, string GlobalName, string BaseUrl, string JiraProjectKey, string Jql,
    string StoryPointField, string IssueType, string Cron, string Timezone, bool Enabled, string SyncScope);
