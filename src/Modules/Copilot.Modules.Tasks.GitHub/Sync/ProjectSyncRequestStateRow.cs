namespace Copilot.Modules.Tasks.GitHub.Sync;

public sealed record ProjectSyncRequestStateRow(int Repos, bool Locked, bool Due, string? Status, DateTimeOffset? StartedAt, DateTimeOffset? FinishedAt,
    string Error, int Count);
