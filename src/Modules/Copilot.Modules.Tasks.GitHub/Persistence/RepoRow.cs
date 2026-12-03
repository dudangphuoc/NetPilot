namespace Copilot.Modules.Tasks.GitHub.Persistence;

public sealed record RepoRow(Guid Id, long? InstallationId, string Owner, string Name, string[] AllowedMethods, DateTimeOffset NextSyncAt, DateTimeOffset UpdatedAt,
    string? LastStatus, string? LastError, DateTimeOffset? LastSyncedAt);
