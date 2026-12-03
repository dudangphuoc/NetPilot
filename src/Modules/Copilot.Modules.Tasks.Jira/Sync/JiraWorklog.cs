namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed record JiraWorklog(string Id, JiraPerson? Author, int Seconds, DateTimeOffset StartedAt, string Note);
