using Copilot.Data;

namespace Copilot.Modules.Knowledge.Persistence;

public static partial class StoreSql
{
    [SqlQuery("Knowledge/ResolveWorkspaceStore.sql")]
    public static partial Task<WorkspaceStoreRow?> ResolveWorkspaceStoreAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Knowledge/GetStoreConfig.sql")]
    public static partial Task<StoreConfigRow?> GetStoreConfigAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Knowledge/ListStores.sql")]
    public static partial Task<List<StoreRow>> ListStoresAsync(this IReadSession db, Guid? workspaceId, CancellationToken ct);

    [SqlQuery("Knowledge/InsertStore.sql")]
    public static partial Task InsertStoreAsync(this IWriteSession db, Guid id, Guid? workspaceId, string kind, string name, string endpoint, string collection,
        byte[]? secret, int? keyVersion, string secretHint, bool isDefault, Guid createdBy, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/UpdateStore.sql")]
    public static partial Task<int> UpdateStoreAsync(this IWriteSession db, Guid id, Guid? workspaceId, string name, string endpoint, string collection,
        byte[]? secret, int? keyVersion, string secretHint, bool isDefault, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/ClearDefaultStore.sql")]
    public static partial Task ClearDefaultStoreAsync(this IWriteSession db, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/PinDefaultStore.sql")]
    public static partial Task PinDefaultStoreAsync(this IWriteSession db, Guid newDefault, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/StoreInUse.sql")]
    public static partial Task<bool> StoreInUseAsync(this IReadSession db, Guid id, CancellationToken ct);

    [SqlQuery("Knowledge/DeleteStore.sql")]
    public static partial Task<int> DeleteStoreAsync(this IWriteSession db, Guid id, Guid? workspaceId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/WorkspaceStoreStatus.sql")]
    public static partial Task<StoreStatusRow?> WorkspaceStoreStatusAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Knowledge/Quotas.sql")]
    public static partial Task<QuotaRow?> QuotasAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Knowledge/Usage.sql")]
    public static partial Task<UsageRow?> UsageAsync(this IReadSession db, Guid workspaceId, Guid? excludeSource, CancellationToken ct);

    [SqlQuery("Knowledge/SetDefaultQuota.sql")]
    public static partial Task SetDefaultQuotaAsync(this IWriteSession db, long maxChunks, long maxPackBytes, CancellationToken ct);

    [SqlQuery("Knowledge/UpsertWorkspaceQuota.sql")]
    public static partial Task UpsertWorkspaceQuotaAsync(this IWriteSession db, Guid workspaceId, long maxChunks, long maxPackBytes, CancellationToken ct);

    [SqlQuery("Knowledge/ClearWorkspaceQuota.sql")]
    public static partial Task ClearWorkspaceQuotaAsync(this IWriteSession db, Guid workspaceId, CancellationToken ct);
}
