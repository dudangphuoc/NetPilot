using Copilot.Data;

namespace Copilot.Modules.Tasks.GitHub.Persistence;

public static partial class TasksGitHubGlobalSql
{
    [SqlQuery("Tasks_github/GlobalList.sql")]
    public static partial Task<List<GitHubGlobalRow>> GlobalListAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Tasks_github/GlobalGet.sql")]
    public static partial Task<GitHubGlobalSecretRow?> GlobalGetAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_github/GlobalInsert.sql")]
    public static partial Task GlobalInsertAsync(this IWriteSession db, Guid id, string name, string kind, string? appId, string? clientId, byte[]? privateKey,
        byte[]? clientSecret, byte[]? token, string? tokenLogin, byte[]? webhookSecret, int pollMinutes, int keyVersion, Guid? updatedBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/GlobalUpdate.sql")]
    public static partial Task<int?> GlobalUpdateAsync(this IWriteSession db, Guid id, string name, string? appId, string? clientId, byte[]? privateKey,
        byte[]? clientSecret, byte[]? token, string? tokenLogin, byte[]? webhookSecret, int pollMinutes, int keyVersion, Guid? updatedBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/GlobalDelete.sql")]
    public static partial Task<int?> GlobalDeleteAsync(this IWriteSession db, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_github/GlobalNameTaken.sql")]
    public static partial Task<bool> GlobalNameTakenAsync(this IReadSession db, string name, Guid id, CancellationToken ct);

    [SqlQuery("Tasks_github/BindingGet.sql")]
    public static partial Task<GitHubBindingRow?> BindingGetAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Tasks_github/BindingSet.sql")]
    public static partial Task BindingSetAsync(this IWriteSession db, Guid workspaceId, Guid globalConnectionId, Guid? updatedBy, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Tasks_github/InsertGlobalDelivery.sql")]
    public static partial Task InsertGlobalDeliveryAsync(this IWriteSession db, Guid id, string deliveryId, string eventName, string payload, DateTimeOffset now,
        Guid globalConnectionId, CancellationToken ct);

    [SqlQuery("Tasks_github/FindGlobalReposByName.sql")]
    public static partial Task<List<RepoRefRow>> FindGlobalReposByNameAsync(this IReadSession db, Guid globalConnectionId, string owner, string name,
        long? installationId, CancellationToken ct);

    [SqlQuery("Tasks_github/GlobalBoundRepos.sql")]
    public static partial Task<List<GitHubRepoNameRow>> GlobalBoundReposAsync(this IReadSession db, Guid globalConnectionId, CancellationToken ct);

    [SqlQuery("Tasks_github/MigrateLegacyApps.sql")]
    public static partial Task<List<GitHubLegacyAppRow>> MigrateLegacyAppsAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Tasks_github/MigrateLegacyTokens.sql")]
    public static partial Task<List<GitHubLegacyTokenRow>> MigrateLegacyTokensAsync(this IReadSession db, CancellationToken ct);

    [SqlQuery("Tasks_github/MigrateGlobalByApp.sql")]
    public static partial Task<Guid?> MigrateGlobalByAppAsync(this IReadSession db, string appId, CancellationToken ct);

    [SqlQuery("Tasks_github/MigrateGlobalByLogin.sql")]
    public static partial Task<Guid?> MigrateGlobalByLoginAsync(this IReadSession db, string tokenLogin, CancellationToken ct);

    [SqlQuery("Tasks_github/MigrateBind.sql")]
    public static partial Task MigrateBindAsync(this IWriteSession db, Guid workspaceId, Guid globalConnectionId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Tasks_github/MigrateInstallations.sql")]
    public static partial Task MigrateInstallationsAsync(this IWriteSession db, Guid workspaceId, Guid globalConnectionId, CancellationToken ct);

    [SqlQuery("Tasks_github/MigrateUserTokens.sql")]
    public static partial Task<int> MigrateUserTokensAsync(this IWriteSession db, Guid workspaceId, Guid globalConnectionId, CancellationToken ct);

    [SqlQuery("Tasks_github/GlobalSyncNow.sql")]
    public static partial Task<int> GlobalSyncNowAsync(this IWriteSession db, Guid globalConnectionId, DateTimeOffset now, CancellationToken ct);
}
