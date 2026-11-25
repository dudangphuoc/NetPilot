using Copilot.Data;
using Copilot.Spikes.Mem;

// S8: Npgsql slim + pgvector through the .sql source generator in AOT (vector passed as real[] and cast in SQL).
var sources = DataSources.Create(Environment.GetEnvironmentVariable("SPIKE_PG") ?? "Host=127.0.0.1;Port=55432;Username=postgres;Password=spike;Database=copilot");
await using (var w = new WriteSession(sources))
{
    await w.CreateSchemaAsync(default);
    var ws = Guid.CreateVersion7();
    await w.InsertChunkAsync(Guid.CreateVersion7(), ws, "doc-1", "Hà Nội trời nắng", [1f, 0f, 0f], default);
    await w.InsertChunkAsync(Guid.CreateVersion7(), ws, "doc-2", "Huế mưa", [0f, 1f, 0f], default);
    await w.InsertChunkAsync(Guid.CreateVersion7(), ws, "doc-3", "Hà Nội se lạnh", [0.9f, 0.1f, 0f], default);
    await using var r = new ReadSession(sources);
    var hits = await r.SearchChunksAsync([1f, 0.05f, 0f], ws, 2, default);
    foreach (var h in hits) Console.WriteLine($"[hit] {h.SourceId} {h.Score:0.000} {h.Text} [{string.Join(",", h.Embedding)}]");
    return hits.Count == 2 && hits[0].SourceId is "doc-1" or "doc-3" ? 0 : 1;
}
