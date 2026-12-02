using Copilot.Data;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Knowledge.Context;

public sealed class ContextReader(IServiceScopeFactory scopes, EmbeddingClient embeddings, IClock clock) : IContextReader
{
    public const int MaxSearch = 20;
    public const int SnippetChars = 400;

    public async Task<IReadOnlyList<ContextEntry>> ListAsync(ContextScope scope, string? layer, string? kind, string? after, int limit, CancellationToken ct)
    {
        var rows = await ReadAsync(db => db.ContextVisibleEntriesAsync(scope.WorkspaceId, scope.UserId, layer ?? "", kind ?? "", after ?? "",
            Math.Clamp(limit, 1, 1000), ct));
        return [.. rows.Select(Entry)];
    }

    public async Task<ContextDocument?> GetAsync(ContextScope scope, string uri, CancellationToken ct)
    {
        if (!ContextUri.TryParse(uri, out var layer, out var pack, out var path)) return null;
        var row = await ReadAsync(db => db.ContextEntryByUriAsync(scope.WorkspaceId, scope.UserId, layer, pack, path, ct));
        if (row is null) return null;
        await TouchAsync([row.Id], ct);
        return new(Entry(row) with { Stale = false }, row.Content);
    }

    public async Task<IReadOnlyList<ContextHit>> SearchAsync(ContextScope scope, string query, int limit, CancellationToken ct)
    {
        ContextRules.RequireQuery(query);
        if (string.IsNullOrWhiteSpace(query)) return [];
        var take = Math.Clamp(limit, 1, MaxSearch);
        var vector = EmbeddingClient.ToVector((await embeddings.EmbedAsync([query], ct))[0]);
        var rows = await ReadAsync(db => db.ContextSearchChunksAsync(vector, scope.WorkspaceId, scope.UserId, take * 4, ct));
        var hits = rows.GroupBy(r => r.Id).Select(g => g.MaxBy(r => r.Score)!).OrderByDescending(r => r.Score).Take(take)
            .Select(r => new ContextHit(new ContextEntry(r.Id, ContextUri.Format(r.Layer, r.Pack, r.Path), r.Layer, r.Pack, r.Path, r.Kind, r.Title, r.Summary,
                r.Version, false), r.Score, r.Text.Length > SnippetChars ? r.Text[..ContextRules.SafeEnd(r.Text, SnippetChars)] : r.Text)).ToList();
        if (hits.Count > 0) await TouchAsync([.. hits.Select(h => h.Entry.Id)], ct);
        return hits;
    }

    public async Task<IReadOnlyList<ContextPrompt>> PromptsAsync(ContextScope scope, CancellationToken ct)
    {
        var rows = await ReadAsync(db => db.ContextSkillEntriesAsync(scope.WorkspaceId, scope.UserId, ct));
        var taken = new HashSet<string>(StringComparer.Ordinal);
        var prompts = new List<ContextPrompt>(rows.Count);
        foreach (var row in rows)
        {
            var name = UniqueName($"{row.Layer}.{row.Pack}.", Slug(row.Title), taken);
            prompts.Add(new(name, row.Title, row.Summary, ContextUri.Format(row.Layer, row.Pack, row.Path)));
        }
        return prompts;
    }

    public static string Slug(string title)
    {
        var chars = title.ToLowerInvariant().Select(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' ? c : '-').ToArray();
        var slug = string.Join('-', new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
        if (slug.Length > 64) slug = slug[..64].TrimEnd('-');
        return slug.Length > 0 ? slug : "skill";
    }

    private static string UniqueName(string prefix, string slug, HashSet<string> taken)
    {
        var name = prefix + slug;
        for (var n = 2; !taken.Add(name); n++) name = $"{prefix}{slug}-{n}";
        return name;
    }

    private static ContextEntry Entry(ContextEntryRow r) =>
        new(r.Id, ContextUri.Format(r.Layer, r.Pack, r.Path), r.Layer, r.Pack, r.Path, r.Kind, r.Title, r.Summary, r.Version, r.Stale);

    private async Task TouchAsync(Guid[] ids, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWriteSession>().ContextTouchItemsAsync(ids, clock.UtcNow, ct);
    }

    private async Task<T> ReadAsync<T>(Func<IReadSession, Task<T>> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await body(scope.ServiceProvider.GetRequiredService<IReadSession>());
    }
}
