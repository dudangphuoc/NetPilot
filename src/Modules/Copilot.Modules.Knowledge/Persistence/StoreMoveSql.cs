using Copilot.Data;
using Copilot.Modules.Knowledge.Stores;

namespace Copilot.Modules.Knowledge.Persistence;

public static partial class StoreMoveSql
{
    [SqlQuery("Knowledge/CountMovableSources.sql")]
    public static partial Task<int> CountMovableSourcesAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Knowledge/StartStoreMove.sql")]
    public static partial Task<int> StartStoreMoveAsync(this IWriteSession db, Guid workspaceId, Guid current, Guid target, int total, DateTimeOffset now,
        CancellationToken ct);

    [SqlQuery("Knowledge/KeepWorkspaceStore.sql")]
    public static partial Task<int> KeepWorkspaceStoreAsync(this IWriteSession db, Guid workspaceId, Guid current, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/ClaimStoreMove.sql")]
    public static partial Task<StoreMoveRow?> ClaimStoreMoveAsync(this IWriteSession db, DateTimeOffset now, Guid lease, CancellationToken ct);

    [SqlQuery("Knowledge/MovableSources.sql")]
    public static partial Task<List<MovableSourceRow>> MovableSourcesAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Knowledge/MoveProgress.sql")]
    public static partial Task<int> MoveProgressAsync(this IWriteSession db, Guid workspaceId, Guid target, Guid lease, int done, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/MoveState.sql")]
    public static partial Task<MoveStateRow?> MoveStateAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Knowledge/FinishStoreMove.sql")]
    public static partial Task<int> FinishStoreMoveAsync(this IWriteSession db, Guid workspaceId, Guid target, Guid lease, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/FailStoreMove.sql")]
    public static partial Task<int> FailStoreMoveAsync(this IWriteSession db, Guid workspaceId, Guid target, Guid lease, string error, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/DeferStoreMove.sql")]
    public static partial Task DeferStoreMoveAsync(this IWriteSession db, Guid workspaceId, Guid target, Guid lease, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/StaleSources.sql")]
    public static partial Task<List<SourceMeta>> StaleSourcesAsync(this IReadSession db, Guid workspaceId, CancellationToken ct);

    [SqlQuery("Knowledge/HoldStoreLease.sql")]
    public static partial Task<int> HoldStoreLeaseAsync(this IWriteSession db, Guid workspaceId, Guid store, Guid lease, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Knowledge/ReleaseStoreLease.sql")]
    public static partial Task ReleaseStoreLeaseAsync(this IWriteSession db, Guid workspaceId, Guid lease, CancellationToken ct);
}
