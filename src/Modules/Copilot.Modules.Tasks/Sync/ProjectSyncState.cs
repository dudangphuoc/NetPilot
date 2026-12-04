namespace Copilot.Modules.Tasks.Sync;

public sealed record ProjectSyncState(string Source, string State, DateTimeOffset? StartedAt, DateTimeOffset? FinishedAt, string Error, int Count);
