using System.Collections.Concurrent;
using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Modules.Knowledge.Stores;

public sealed class VectorStoreRegistry(IServiceScopeFactory scopes, IEnumerable<IVectorStoreFactory> factories, SecretBox box, StoreHostGuard guard,
    IClock clock) : IDisposable
{
    private static readonly TimeSpan Recheck = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Grace = TimeSpan.FromMinutes(15);
    private readonly ConcurrentDictionary<Guid, StoreEntry> _cache = new();
    private readonly ConcurrentQueue<RetiredStore> _retired = new();
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<string, IVectorStoreFactory> _factories = factories.ToDictionary(f => f.Kind, StringComparer.Ordinal);

    public bool Supports(string kind) => _factories.ContainsKey(kind);

    public async Task<IVectorStore> GetAsync(Guid storeId, CancellationToken ct)
    {
        var now = clock.UtcNow;
        if (_cache.TryGetValue(storeId, out var hit) && now - hit.CheckedAt < Recheck) return hit.Store;
        await _gate.WaitAsync(ct);
        try
        {
            DisposeRetired(now);
            if (_cache.TryGetValue(storeId, out hit) && now - hit.CheckedAt < Recheck) return hit.Store;
            var prepared = await PrepareAsync(await LoadAsync(storeId, ct), ct);
            if (hit is not null && hit.Fingerprint == prepared.Fingerprint)
            {
                _cache[storeId] = hit with { CheckedAt = now };
                return hit.Store;
            }
            var store = prepared.Factory.Create(prepared.Settings);
            try { await store.EnsureAsync(ct); }
            catch { Release(store); throw; }
            _cache[storeId] = new StoreEntry(store, prepared.Fingerprint, now);
            if (hit is not null) Retire(hit.Store);
            return store;
        }
        finally { _gate.Release(); }
    }

    public async Task<StoreConfigRow> LoadAsync(Guid storeId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IReadSession>().GetStoreConfigAsync(storeId, ct)
            ?? throw new NotFoundException("KNOWLEDGE_STORE_NOT_FOUND", "No such vector store");
    }

    public async Task<IVectorStore> OpenAsync(StoreConfigRow row, CancellationToken ct)
    {
        var prepared = await PrepareAsync(row, ct);
        return prepared.Factory.Create(prepared.Settings);
    }

    private async Task<PreparedStore> PrepareAsync(StoreConfigRow row, CancellationToken ct)
    {
        if (!_factories.TryGetValue(row.Kind, out var factory))
            throw new PreconditionException("KNOWLEDGE_STORE_KIND", $"Vector store kind {row.Kind} is not available on this node");
        var secret = row.Secret is { } sealedSecret && row.KeyVersion is { } version ? box.Open(sealedSecret, version, row.Id) : "";
        var guarded = row.WorkspaceId is not null && !guard.AllowPrivate;
        var pinned = "";
        if (guarded && row.Kind == StoreKinds.PgVector)
        {
            secret = await guard.PinPostgresAsync(secret, ct);
            pinned = PgVectorConnection.Parse(secret).Host ?? "";
        }
        else if (guarded) await guard.CheckAsync(row.Kind, row.Endpoint, secret, ct);
        var settings = new VectorStoreSettings(row.Id, row.Kind, row.Endpoint, row.Collection, secret, EmbeddingClient.Dimensions, guarded ? guard : null);
        return new PreparedStore(factory, settings, Fingerprint(row) + "\n" + pinned);
    }

    public void Invalidate(Guid storeId)
    {
        if (_cache.TryGetValue(storeId, out var entry)) _cache[storeId] = entry with { CheckedAt = DateTimeOffset.MinValue };
    }

    public void Remove(Guid storeId)
    {
        if (_cache.TryRemove(storeId, out var entry)) Retire(entry.Store);
    }

    public static void Release(IVectorStore store)
    {
        if (store is not BuiltinVectorStore) (store as IDisposable)?.Dispose();
    }

    public void Dispose()
    {
        foreach (var entry in _cache.Values) Release(entry.Store);
        _cache.Clear();
        while (_retired.TryDequeue(out var retired)) Release(retired.Store);
        _gate.Dispose();
    }

    private static string Fingerprint(StoreConfigRow row) =>
        $"{row.Kind}\n{row.WorkspaceId}\n{row.Endpoint}\n{row.Collection}\n{row.KeyVersion}\n{(row.Secret is null ? "" : Convert.ToHexString(row.Secret))}";

    private void Retire(IVectorStore store) => _retired.Enqueue(new RetiredStore(store, clock.UtcNow));

    private void DisposeRetired(DateTimeOffset now)
    {
        while (_retired.TryPeek(out var oldest) && now - oldest.At >= Grace && _retired.TryDequeue(out var retired)) Release(retired.Store);
    }
}
