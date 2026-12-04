namespace Copilot.Scenarios;

public sealed record JiraConnectionSetup(Guid ProjectId, Guid? Id, string Name, string BaseUrl, string AuthEmail, string? ApiToken, string Jql,
    string StoryPointField, string IssueType, string Cron, string Timezone, bool Enabled, string? WebhookSecret = null, string JiraProjectKey = "");
