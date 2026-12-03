namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed record JiraComment(string Id, JiraPerson? Author, string Body, DateTimeOffset At, DateTimeOffset? Updated = null);
