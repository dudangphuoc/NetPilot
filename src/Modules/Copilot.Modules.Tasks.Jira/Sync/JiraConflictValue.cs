namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed record JiraConflictValue(string? Base, string? Local, string? Remote);
