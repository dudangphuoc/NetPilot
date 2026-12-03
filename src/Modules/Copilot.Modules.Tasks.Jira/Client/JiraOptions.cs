namespace Copilot.Modules.Tasks.Jira.Client;

public sealed record JiraOptions(bool AllowAnyHost, int MaxIssuesPerRun, TimeSpan RunTimeout, int MinIntervalMinutes);
