namespace Copilot.Modules.Tasks.Jira.Global;

public sealed record JiraCleanupResult(int Count, IReadOnlyList<string> SampleKeys);
