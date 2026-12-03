namespace Copilot.Modules.Tasks.Jira.Client;

public sealed record JiraTransition(string Id, string Name, string ToStatus, string ToCategory);
