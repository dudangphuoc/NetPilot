using Copilot.Data;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Knowledge.Context.Run;

public sealed class ContextRelevance(IServiceScopeFactory scopes, EmbeddingClient embeddings, string question, ILogger log)
{
    private const int MaxQuestionChars = 4000;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly Dictionary<Guid, double> known = [];
    private bool embedded;
    private bool failed;
    private string? vector;

    public async Task<IReadOnlyDictionary<Guid, double>?> DistancesAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        var query = await VectorAsync(ct);
        if (query is null || failed) return null;
        var missing = ids.Where(id => !known.ContainsKey(id)).Distinct().ToArray();
        if (missing.Length == 0) return known;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var rows = await scope.ServiceProvider.GetRequiredService<IReadSession>().RunItemDistancesAsync(query, missing, ct);
            foreach (var row in rows) known[row.ItemId] = row.Distance;
            foreach (var id in missing) known.TryAdd(id, double.PositiveInfinity);
            return known;
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            failed = true;
            log.LogWarning(e, "reading context distances failed; context items are kept in path order for the rest of this call");
            return null;
        }
    }

    private async Task<string?> VectorAsync(CancellationToken ct)
    {
        if (embedded) return vector;
        embedded = true;
        if (string.IsNullOrWhiteSpace(question)) return null;
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(Timeout);
        try
        {
            var text = question.Length > MaxQuestionChars ? question[..MaxQuestionChars] : question;
            vector = EmbeddingClient.ToVector((await embeddings.EmbedAsync([text], limit.Token))[0]);
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            log.LogWarning(e, "embedding the run question failed or timed out; context items are kept in path order");
        }
        return vector;
    }
}
