using Copilot.Data;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Modules.Knowledge.Stores;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Knowledge.Ingestion;

public sealed class StoreMover(IServiceScopeFactory scopes, VectorStoreRegistry registry, ChunkPackStore packs, IClock clock, ILogger<StoreMover> log)
{
    private const int Attempts = 3;

    public async Task<bool> RunOnceAsync(CancellationToken ct)
    {
        var lease = Ids.New();
        var row = await WriteAsync(db => db.ClaimStoreMoveAsync(clock.UtcNow, lease, ct));
        if (row?.TargetStoreId is not { } target) return row is not null;
        var move = new StoreMove(row.WorkspaceId, row.StoreId, target, lease);
        try { await MoveAsync(move, ct); }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning(e, "knowledge store move of workspace {Workspace} to {Target} failed", move.WorkspaceId, target);
            var error = e.Message.Length > 500 ? e.Message[..500] : e.Message;
            await WriteAsync(db => db.FailStoreMoveAsync(move.WorkspaceId, target, lease, error, clock.UtcNow, CancellationToken.None));
        }
        return true;
    }

    private async Task MoveAsync(StoreMove move, CancellationToken ct)
    {
        await (await registry.GetAsync(move.TargetId, ct)).EnsureAsync(ct);
        var sources = await ReadAsync(db => db.MovableSourcesAsync(move.WorkspaceId, ct));
        List<Guid> copied = [with(capacity: sources.Count)];
        for (var i = 0; i < sources.Count; i++)
        {
            if (!await ProgressAsync(move, i, ct)) return;
            if (await CopySourceAsync(move, sources[i].SourceId, ct)) copied.Add(sources[i].SourceId);
        }
        if (!await ProgressAsync(move, sources.Count, ct)) return;
        if (!await VerifyAsync(move, [.. sources.Select(x => x.SourceId)], ct))
        {
            await WriteAsync(db => db.DeferStoreMoveAsync(move.WorkspaceId, move.TargetId, move.Lease, clock.UtcNow, ct));
            return;
        }
        if (await WriteAsync(db => db.FinishStoreMoveAsync(move.WorkspaceId, move.TargetId, move.Lease, clock.UtcNow, ct)) == 0) return;
        log.LogInformation("knowledge workspace {Workspace} moved to store {Target}", move.WorkspaceId, move.TargetId);
        try { await ClearOldAsync(move, copied, ct); }
        finally { await WriteAsync(db => db.ReleaseStoreLeaseAsync(move.WorkspaceId, move.Lease, CancellationToken.None)); }
    }

    private async Task<bool> ProgressAsync(StoreMove move, int done, CancellationToken ct) =>
        await WriteAsync(db => db.MoveProgressAsync(move.WorkspaceId, move.TargetId, move.Lease, done, clock.UtcNow, ct)) == 1;

    private async Task<bool> CopySourceAsync(StoreMove move, Guid sourceId, CancellationToken ct)
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            if (await ReadAsync(db => db.GetSourceAsync(move.WorkspaceId, sourceId, ct)) is not { Status: "ready" } live) return false;
            var pack = await packs.LoadAsync(move.WorkspaceId, sourceId, ct) ?? await ExportAsync(move, live, ct);
            if (pack is null) continue;
            var meta = new SourceMeta(live.Id, live.ThreadId, live.OwnerUserId, live.InstanceWide);
            await (await registry.GetAsync(move.TargetId, ct)).ReplaceSourceAsync(move.WorkspaceId, meta, pack.Value.Chunks, ct);
            if (await packs.StampAsync(move.WorkspaceId, sourceId, ct) == pack.Value.Stamp) return true;
        }
        throw new InvalidOperationException($"KNOWLEDGE_STORE_MOVE: source {sourceId} kept changing while it was copied");
    }

    private async Task<(List<VectorChunk> Chunks, DateTimeOffset Stamp)?> ExportAsync(StoreMove move, SourceRow live, CancellationToken ct)
    {
        var current = await registry.GetAsync(move.CurrentId, ct);
        var chunks = (await current.ExportSourceAsync(move.WorkspaceId, live.Id, ct)).OrderBy(c => c.Ordinal).ToList();
        if (chunks.Count == 0 || chunks.Count != live.Chunks)
        {
            var again = await ReadAsync(db => db.GetSourceAsync(move.WorkspaceId, live.Id, ct));
            if (again is { Status: "ready" } && again.Chunks == live.Chunks && again.UpdatedAt == live.UpdatedAt
                && await packs.StampAsync(move.WorkspaceId, live.Id, ct) is null)
                throw new InvalidOperationException(
                    $"KNOWLEDGE_STORE_MOVE: the current store holds {chunks.Count} chunks of source {live.Id}, expected {live.Chunks}");
            return null;
        }
        await packs.InsertIfAbsentAsync(move.WorkspaceId, live.Id, ContentHash.OfChunks(chunks.Select(c => c.Text)), chunks, ct);
        return await packs.LoadAsync(move.WorkspaceId, live.Id, ct);
    }

    private async Task<bool> VerifyAsync(StoreMove move, HashSet<Guid> listed, CancellationToken ct)
    {
        var target = await registry.GetAsync(move.TargetId, ct);
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var state = await ReadAsync(db => db.MoveStateAsync(move.WorkspaceId, ct)) ?? new MoveStateRow(0, 0);
            if (state.Pending > 0) return false;
            var count = await target.CountAsync(move.WorkspaceId, ct);
            if (count > state.Chunks)
            {
                foreach (var stale in await ReadAsync(db => db.StaleSourcesAsync(move.WorkspaceId, ct)))
                    await target.DeleteSourceAsync(move.WorkspaceId, stale.SourceId, ct);
                count = await target.CountAsync(move.WorkspaceId, ct);
            }
            var after = await ReadAsync(db => db.MoveStateAsync(move.WorkspaceId, ct)) ?? new MoveStateRow(0, 0);
            if (after.Pending > 0) return false;
            if (count == after.Chunks) return true;
            if (after != state) continue;
            if ((await ReadAsync(db => db.MovableSourcesAsync(move.WorkspaceId, ct))).Any(x => !listed.Contains(x.SourceId))) return false;
            throw new InvalidOperationException($"KNOWLEDGE_STORE_MOVE: the target store holds {count} chunks of the workspace, expected {after.Chunks}");
        }
        return false;
    }

    private async Task ClearOldAsync(StoreMove move, List<Guid> copied, CancellationToken ct)
    {
        try
        {
            var old = await registry.GetAsync(move.CurrentId, ct);
            foreach (var sourceId in copied)
            {
                if (await WriteAsync(db => db.HoldStoreLeaseAsync(move.WorkspaceId, move.TargetId, move.Lease, clock.UtcNow, ct)) == 0) return;
                await old.DeleteSourceAsync(move.WorkspaceId, sourceId, ct);
            }
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning(e, "clearing workspace {Workspace} from store {Store} failed", move.WorkspaceId, move.CurrentId);
        }
    }

    private async Task<T> ReadAsync<T>(Func<IReadSession, Task<T>> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await body(scope.ServiceProvider.GetRequiredService<IReadSession>());
    }

    private async Task<T> WriteAsync<T>(Func<IWriteSession, Task<T>> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await body(scope.ServiceProvider.GetRequiredService<IWriteSession>());
    }

    private async Task WriteAsync(Func<IWriteSession, Task> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        await body(scope.ServiceProvider.GetRequiredService<IWriteSession>());
    }
}
