using Copilot.Data;
using Copilot.Modules.Knowledge.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Knowledge.Stores;

public sealed class VectorIndex(IServiceScopeFactory scopes, VectorStoreRegistry registry, BuiltinVectorStore builtin) : IVectorIndex
{
    private const int MaxRoutes = 3;

    public async Task<StoreRoute> RouteAsync(Guid workspaceId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var row = await scope.ServiceProvider.GetRequiredService<IReadSession>().ResolveWorkspaceStoreAsync(workspaceId, ct);
        return row is null ? new StoreRoute(StoreKinds.BuiltinId, null)
            : new StoreRoute(row.StoreId, row.State == "migrating" ? row.TargetStoreId : null);
    }

    public async Task ReplaceSourceAsync(Guid workspaceId, SourceMeta source, IReadOnlyList<VectorChunk> chunks, CancellationToken ct)
    {
        if (source.InstanceWide)
        {
            await builtin.ReplaceSourceAsync(workspaceId, source, chunks, ct);
            return;
        }
        var written = new HashSet<Guid>();
        for (var i = 0; i < MaxRoutes; i++)
        {
            var targets = Targets(await RouteAsync(workspaceId, ct)).Where(id => !written.Contains(id)).ToList();
            if (targets.Count == 0) return;
            foreach (var id in targets)
            {
                await (await registry.GetAsync(id, ct)).ReplaceSourceAsync(workspaceId, source, chunks, ct);
                written.Add(id);
            }
        }
    }

    public async Task DeleteSourceAsync(Guid workspaceId, Guid sourceId, CancellationToken ct)
    {
        var route = await RouteAsync(workspaceId, ct);
        foreach (var id in Targets(route).Append(StoreKinds.BuiltinId).Distinct())
            await (await registry.GetAsync(id, ct)).DeleteSourceAsync(workspaceId, sourceId, ct);
    }

    public async Task<Dictionary<string, float[]>> ReusableEmbeddingsAsync(Guid workspaceId, string[] hashes, CancellationToken ct) =>
        (await RouteAsync(workspaceId, ct)).CurrentId == StoreKinds.BuiltinId ? await builtin.ExistingEmbeddingsAsync(workspaceId, hashes, ct) : [];

    public async Task<List<HitRow>> SearchAsync(Guid workspaceId, Guid? userId, Guid? threadId, float[] vector, int limit, CancellationToken ct)
    {
        var store = await registry.GetAsync((await RouteAsync(workspaceId, ct)).CurrentId, ct);
        var local = await store.SearchAsync(workspaceId, userId, threadId, vector, limit, ct);
        var shared = await builtin.SearchInstanceAsync(userId, threadId, vector, limit, ct);
        Dictionary<Guid, string> names = [];
        if (local.Count > 0)
        {
            await using var scope = scopes.CreateAsyncScope();
            var rows = await scope.ServiceProvider.GetRequiredService<IReadSession>().SourceNamesAsync([.. local.Select(h => h.SourceId).Distinct()], workspaceId, ct);
            names = rows.ToDictionary(r => r.Id, r => r.Name);
        }
        var hits = local.Where(h => names.ContainsKey(h.SourceId)).Select(h => new HitRow(h.ChunkId, h.SourceId, names[h.SourceId], h.Ordinal, h.Text, h.Score));
        return [.. hits.Concat(shared).DistinctBy(h => h.Id).OrderByDescending(h => h.Score).Take(limit)];
    }

    public async Task<List<VectorChunk>> ChunksAsync(Guid workspaceId, SourceMeta source, int limit, CancellationToken ct)
    {
        var store = source.InstanceWide ? builtin : await registry.GetAsync((await RouteAsync(workspaceId, ct)).CurrentId, ct);
        return [.. (await store.ExportSourceAsync(workspaceId, source.SourceId, ct)).OrderBy(c => c.Ordinal).Take(limit)];
    }

    private static IEnumerable<Guid> Targets(StoreRoute route) => route.TargetId is { } target ? [route.CurrentId, target] : [route.CurrentId];
}
