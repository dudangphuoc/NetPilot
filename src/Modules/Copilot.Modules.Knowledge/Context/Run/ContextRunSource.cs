using Copilot.Data;
using Copilot.Harness;
using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Knowledge.Context.Run;

public sealed class ContextRunSource(IServiceScopeFactory scopes, ContextSettingsCache settings, EmbeddingClient embeddings, IClock clock,
    ILogger<ContextRunSource> log) : IRunContextSource
{
    private const int MaxRows = 2000;
    private static readonly string[] Patterns = ["context_*"];

    public async ValueTask<RunContext> GetAsync(RunContextRequest request, CancellationToken cancellationToken)
    {
        if (request.Scope.UserId is not { } user) return RunContext.Empty;
        var scope = new ContextScope(request.Scope.WorkspaceId, user);
        ContextSettingsValues values;
        try { values = await settings.GetAsync(cancellationToken); }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            log.LogWarning(e, "context settings could not be read; the run continues without working context");
            return RunContext.Empty;
        }
        var relevance = new ContextRelevance(scopes, embeddings, request.Question, log);
        var draft = new ContextRunDraft();
        if (!request.Attached.Contains(RunContext.General)) await GeneralAsync(scope, request, values, relevance, draft, cancellationToken);
        var servers = Servers(request);
        if (servers.Length > 0 && values.McpTokens > 0) await McpAsync(scope, servers, values.McpTokens, relevance, draft, cancellationToken);
        await TouchAsync(draft.Used, cancellationToken);
        return new RunContext(string.Join("\n\n", draft.Blocks), draft.Attached, draft.Blocks.Count > 0 ? Patterns : []);
    }

    private async Task GeneralAsync(ContextScope scope, RunContextRequest request, ContextSettingsValues values, ContextRelevance relevance,
        ContextRunDraft draft, CancellationToken ct)
    {
        try
        {
            var rows = await ReadAsync(db => db.RunGeneralItemsAsync(scope.WorkspaceId, scope.UserId, MaxRows, ct));
            var sections = new List<ContextSection>();
            foreach (var (layer, heading, budget) in Layers(values))
            {
                var own = rows.Where(r => r.Layer == layer).ToList();
                if (budget <= 0 || own.Count == 0) continue;
                var lines = own.Select(r => new ContextLine(r.Id, r.Path, r.Uri, ContextBlocks.Line(r.Uri, r.Kind, r.Title, r.Summary))).ToList();
                var pick = await PickAsync(lines, (int)own[0].LayerTotal, budget, relevance, ct);
                if (pick.Lines.Count == 0) continue;
                sections.Add(new ContextSection(heading, pick.Lines));
                draft.Used.AddRange(pick.Ids);
            }
            if (sections.Count > 0) draft.Blocks.Add(ContextBlocks.General(sections, Hint(request.ToolNames)));
            draft.Attached.Add(RunContext.General);
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            log.LogWarning(e, "working context could not be built; the run continues without it");
        }
    }

    private async Task McpAsync(ContextScope scope, string[] servers, int budget, ContextRelevance relevance, ContextRunDraft draft, CancellationToken ct)
    {
        try
        {
            var rows = await ReadAsync(db => db.RunMcpItemsAsync(servers, budget * 3, scope.WorkspaceId, scope.UserId, MaxRows, ct));
            foreach (var group in rows.GroupBy(r => r.McpServer).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                var block = await McpBlockAsync(group.Key, [.. group], budget, relevance, draft, ct);
                if (block.Length == 0) continue;
                draft.Blocks.Add(block);
                draft.Attached.Add(RunContext.Mcp(group.Key));
            }
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            log.LogWarning(e, "context for MCP servers could not be built; the run continues without it");
        }
    }

    private static async Task<string> McpBlockAsync(string server, List<ContextRunMcpRow> items, int budget, ContextRelevance relevance,
        ContextRunDraft draft, CancellationToken ct)
    {
        var total = (int)items[0].ServerTotal;
        if (items.Count == total && items.All(i => i.Whole) && items.Sum(i => ContextTokens.Estimate(i.Content)) <= budget)
        {
            draft.Used.AddRange(items.Select(i => i.Id));
            return ContextBlocks.McpFull(server, items.OrderBy(i => Array.IndexOf(ContextLayers.All, i.Layer)).ThenBy(i => i.Path, StringComparer.Ordinal)
                .ThenBy(i => i.Uri, StringComparer.Ordinal));
        }
        var lines = items.Select(i => new ContextLine(i.Id, i.Path, i.Uri, ContextBlocks.Line(i.Uri, i.Kind, i.Title, i.Summary))).ToList();
        var pick = await PickAsync(lines, total, budget, relevance, ct);
        if (pick.Lines.Count == 0) return "";
        draft.Used.AddRange(pick.Ids);
        return ContextBlocks.McpIndex(server, pick.Lines);
    }

    private static async Task<ContextPick> PickAsync(List<ContextLine> lines, int total, int budget, ContextRelevance relevance, CancellationToken ct) =>
        ContextBudget.Fits(lines, total, budget)
            ? ContextBudget.All(lines)
            : ContextBudget.Pick(lines, total, budget, await relevance.DistancesAsync([.. lines.Select(l => l.Id)], ct));

    private async Task TouchAsync(List<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IWriteSession>().RunTouchItemsAsync(clock.UtcNow, [.. ids.Distinct()], ct);
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            log.LogWarning(e, "marking context items as used failed");
        }
    }

    private async Task<T> ReadAsync<T>(Func<IReadSession, Task<T>> body)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await body(scope.ServiceProvider.GetRequiredService<IReadSession>());
    }

    private static string[] Servers(RunContextRequest request) =>
        [.. request.ToolNames.Select(n => n.IndexOf("__", StringComparison.Ordinal) is var i and > 0 ? n[..i] : "").Where(s => s.Length > 0)
            .Distinct(StringComparer.Ordinal).Where(s => !request.Attached.Contains(RunContext.Mcp(s))).Order(StringComparer.Ordinal)];

    private static bool Hint(IReadOnlyList<string> toolNames) => toolNames.Contains("context_get") || toolNames.Contains(ExpertTools.Load);

    private static (string Layer, string Heading, int Budget)[] Layers(ContextSettingsValues values) =>
        [(ContextLayers.Shared, "Shared", values.SharedTokens), (ContextLayers.Workspace, "Workspace", values.WorkspaceTokens),
            (ContextLayers.Personal, "Personal", values.PersonalTokens)];
}
