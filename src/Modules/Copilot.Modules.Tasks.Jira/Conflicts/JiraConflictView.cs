namespace Copilot.Modules.Tasks.Jira.Conflicts;

public sealed record JiraConflictView(Guid ItemId, string JiraKey, string Field, string? Base, string? Local, string? Remote, DateTimeOffset At);
