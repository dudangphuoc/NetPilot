namespace Copilot.Modules.Tasks.Jira.Sync;

public sealed record JiraPullResult(int Requested, int Updated, int Unchanged, int Failed, int Missing, string Error);
