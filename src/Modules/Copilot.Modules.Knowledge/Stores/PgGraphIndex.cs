using Copilot.Data;
using Copilot.Modules.Knowledge.Commands;
using Copilot.Modules.Knowledge.Graph;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Knowledge.Stores;

public sealed class PgGraphIndex(IServiceScopeFactory scopes, IClock clock) : IGraphIndex
{
    public async Task<int> MergeAsync(Guid workspaceId, Guid sourceId, IReadOnlyCollection<GraphEntity> entities, IReadOnlyCollection<GraphRelation> relations,
        CancellationToken ct)
    {
        var unique = entities.DistinctBy(e => e.Key).OrderBy(e => e.Key, StringComparer.Ordinal).ToList();
        if (unique.Count == 0) return 0;
        var links = relations.Distinct().ToList();
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        await db.BeginAsync(ct);
        await db.AcquireGraphLockAsync(workspaceId, ct);
        await db.UpsertEntitiesAsync(workspaceId, sourceId, [.. unique.Select(_ => Ids.New())], [.. unique.Select(e => e.Key)], [.. unique.Select(e => e.Name)],
            [.. unique.Select(e => e.Type)], clock.UtcNow, ct);
        var inserted = links.Count == 0 ? 0
            : await db.InsertRelationsAsync(workspaceId, sourceId, [.. links.Select(r => r.From)], [.. links.Select(r => r.Type)], [.. links.Select(r => r.To)], ct);
        await db.CommitAsync(ct);
        return inserted;
    }

    public async Task DeleteSourceAsync(Guid workspaceId, Guid sourceId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        await db.BeginAsync(ct);
        await db.AcquireGraphLockAsync(workspaceId, ct);
        await db.DeleteSourceGraphAsync(workspaceId, sourceId, ct);
        await db.CommitAsync(ct);
    }

    public async Task<List<string[]>> NeighborsAsync(Guid workspaceId, IReadOnlyCollection<string> terms, CancellationToken ct)
    {
        var patterns = terms.Where(t => t.Length >= 3).Distinct(StringComparer.Ordinal).Take(6).Select(t => "%" + EscapeLike(t) + "%").ToArray();
        if (patterns.Length == 0) return [];
        await using var scope = scopes.CreateAsyncScope();
        var rows = await scope.ServiceProvider.GetRequiredService<IReadSession>().GraphNeighborsAsync(workspaceId, patterns, ct);
        return [.. rows.Select(r => new[] { r.FromName, r.Type, r.ToName })];
    }

    public async Task<GraphView> ViewAsync(Guid workspaceId, GraphFilter filter, CancellationToken ct)
    {
        var limit = Math.Clamp(filter.Limit > 0 ? filter.Limit : 300, 1, 2000);
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IReadSession>();
        var nodes = filter.Focus.Length > 0
            ? await db.GraphFocusNodesAsync(workspaceId, filter.Focus, limit + 1, ct)
            : await db.GraphNodesAsync(workspaceId, filter.Types, filter.Query.Trim(), filter.SourceId, limit + 1, ct);
        var truncated = nodes.Count > limit;
        if (truncated) nodes.RemoveRange(limit, nodes.Count - limit);
        var edges = nodes.Count == 0 ? [] : await db.GraphEdgesAsync(workspaceId, [.. nodes.Select(n => n.Key)], ct);
        var counts = await db.GraphCountsAsync(workspaceId, ct) ?? new GraphCountsRow(0, 0);
        var types = await db.GraphTypesAsync(workspaceId, ct);
        return new GraphView(nodes, edges, counts.Entities, counts.Relations, types, truncated);
    }

    public async Task<(int Entities, int Relations)> CountsAsync(Guid workspaceId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var counts = await scope.ServiceProvider.GetRequiredService<IReadSession>().GraphCountsAsync(workspaceId, ct) ?? new GraphCountsRow(0, 0);
        return (counts.Entities, counts.Relations);
    }

    private static string EscapeLike(string term) =>
        term.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal);
}
