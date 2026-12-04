namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed record JiraKeyPullResult(int Requested, int Created, int Updated, int Unchanged, int Failed, int Missing, string Error,
    IReadOnlyList<JiraKeyPullItem> Items);
