namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed record JiraMergeResult(List<string> Pull, List<string> Push, Dictionary<string, JiraConflictValue> Conflicts, Dictionary<string, string?> Base);
