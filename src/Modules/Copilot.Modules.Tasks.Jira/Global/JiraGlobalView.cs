namespace Copilot.Modules.Tasks.Jira.Global;

public sealed record JiraGlobalView(Guid Id, string Name, string BaseUrl, string AuthEmail, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, int Projects, bool Webhook,
    int PollMinutes, DateTimeOffset? LastSyncAt, DateTimeOffset? NextRunAt, string LastError = "");
