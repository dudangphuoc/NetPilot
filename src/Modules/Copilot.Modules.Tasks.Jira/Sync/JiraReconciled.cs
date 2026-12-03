using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed record JiraReconciled(JiraOutcome Outcome, JiraMergeResult Merge, IReadOnlyDictionary<string, string?> Local, ItemRow Item);
