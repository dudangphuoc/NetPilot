using Copilot.Data;

namespace Copilot.Modules.Knowledge.Persistence;

public static partial class ConnectorSql
{
    [SqlQuery("Knowledge/InsertConnector.sql")]
    public static partial Task InsertConnectorAsync(this IWriteSession db, Guid id, Guid workspaceId, string kind, string scope, string name, string config,
        byte[]? secret, int? keyVersion, string secretHint, string cron, string timezone, bool enabled, bool keepDeleted, int maxDocuments, Guid? ownerUserId,
        Guid createdBy, DateTimeOffset? nextRunAt, DateTimeOffset now, string target, Guid? contextPackId, CancellationToken ct);

    [SqlQuery("Knowledge/UpdateConnector.sql")]
    public static partial Task<int> UpdateConnectorAsync(this IWriteSession db, Guid workspaceId, Guid id, string name, string config, string cron,
        string timezone, bool enabled, bool keepDeleted, int maxDocuments, DateTimeOffset? nextRunAt, byte[]? secret, int? keyVersion, string secretHint,
        bool resetCursor, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/GetConnector.sql")]
    public static partial Task<ConnectorRow?> GetConnectorAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Knowledge/ListConnectors.sql")]
    public static partial Task<List<ConnectorRow>> ListConnectorsAsync(this IReadSession db, Guid workspaceId, bool canManage, bool isAdmin, Guid userId,
        CancellationToken ct);

    [SqlQuery("Knowledge/LatestConnectorRuns.sql")]
    public static partial Task<List<ConnectorRunRow>> LatestConnectorRunsAsync(this IReadSession db, Guid workspaceId, Guid[] connectorIds, CancellationToken ct);

    [SqlQuery("Knowledge/ListConnectorRuns.sql")]
    public static partial Task<List<ConnectorRunRow>> ListConnectorRunsAsync(this IReadSession db, Guid workspaceId, Guid connectorId, int limit,
        CancellationToken ct);

    [SqlQuery("Knowledge/GetConnectorRun.sql")]
    public static partial Task<ConnectorRunRow?> GetConnectorRunAsync(this IReadSession db, Guid workspaceId, Guid id, CancellationToken ct);

    [SqlQuery("Knowledge/DeleteConnector.sql")]
    public static partial Task<int> DeleteConnectorAsync(this IWriteSession db, Guid workspaceId, Guid id, bool purge, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/DetachConnectorSources.sql")]
    public static partial Task<int> DetachConnectorSourcesAsync(this IWriteSession db, Guid workspaceId, Guid connectorId, CancellationToken ct);

    [SqlQuery("Knowledge/RequestConnectorRun.sql")]
    public static partial Task<int> RequestConnectorRunAsync(this IWriteSession db, Guid workspaceId, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/AcquireConnectorLock.sql")]
    public static partial Task AcquireConnectorLockAsync(this IWriteSession db, CancellationToken ct);

    [SqlQuery("Knowledge/ClaimConnector.sql")]
    public static partial Task<ClaimedConnector?> ClaimConnectorAsync(this IWriteSession db, DateTimeOffset now, Guid lease, int workspaceCap, CancellationToken ct);

    [SqlQuery("Knowledge/InterruptConnectorRuns.sql")]
    public static partial Task<int> InterruptConnectorRunsAsync(this IWriteSession db, Guid workspaceId, Guid connectorId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/InsertConnectorRun.sql")]
    public static partial Task InsertConnectorRunAsync(this IWriteSession db, Guid id, Guid connectorId, Guid workspaceId, string trigger, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Knowledge/HoldConnectorLease.sql")]
    public static partial Task<int> HoldConnectorLeaseAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid lease, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/FinishConnectorRun.sql")]
    public static partial Task<int> FinishConnectorRunAsync(this IWriteSession db, Guid workspaceId, Guid connectorId, Guid runId, Guid lease, string status,
        string cursor, int added, int updated, int deleted, int skipped, int failed, string error, DateTimeOffset? nextRunAt, DateTimeOffset startedAt,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/TrimConnectorRuns.sql")]
    public static partial Task<int> TrimConnectorRunsAsync(this IWriteSession db, Guid workspaceId, Guid connectorId, CancellationToken ct);

    [SqlQuery("Knowledge/ConnectorSources.sql")]
    public static partial Task<List<ConnectorSourceRow>> ConnectorSourcesAsync(this IReadSession db, Guid workspaceId, Guid connectorId, int limit,
        CancellationToken ct);

    [SqlQuery("Knowledge/GetConnectorSource.sql")]
    public static partial Task<ConnectorSourceRow?> GetConnectorSourceAsync(this IReadSession db, Guid workspaceId, Guid connectorId, string externalId,
        CancellationToken ct);

    [SqlQuery("Knowledge/InsertConnectorSource.sql")]
    public static partial Task<int> InsertConnectorSourceAsync(this IWriteSession db, Guid id, Guid workspaceId, Guid connectorId, Guid fileId, string name,
        string mediaType, string externalId, string version, string documentSha256, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/UpdateConnectorSource.sql")]
    public static partial Task<Guid?> UpdateConnectorSourceAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid connectorId, Guid fileId, string name,
        string mediaType, string version, string documentSha256, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/DeleteConnectorSource.sql")]
    public static partial Task<int> DeleteConnectorSourceAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid connectorId, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Knowledge/SetSourceVersion.sql")]
    public static partial Task<int> SetSourceVersionAsync(this IWriteSession db, Guid workspaceId, Guid id, string version, CancellationToken ct);

    [SqlQuery("Knowledge/ClaimConnectorPurge.sql")]
    public static partial Task<ClaimedConnector?> ClaimConnectorPurgeAsync(this IWriteSession db, DateTimeOffset now, Guid lease, CancellationToken ct);

    [SqlQuery("Knowledge/ReleaseConnectorPurge.sql")]
    public static partial Task<int> ReleaseConnectorPurgeAsync(this IWriteSession db, Guid workspaceId, Guid id, Guid lease, bool done, DateTimeOffset now,
        CancellationToken ct);
}
