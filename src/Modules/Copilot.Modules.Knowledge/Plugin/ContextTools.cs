using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Harness;
using Copilot.Modules.Knowledge.Context;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Knowledge.Plugin;

public static class ContextTools
{
    public static readonly ToolPlugin Plugin = new("context", "Ngữ cảnh làm việc",
        "Read the shared, workspace and personal working context (skills, agents, hooks, rules, conventions) by URI, list it or search it by meaning.",
        ["context_*"], ["ngữ cảnh", "kỹ năng", "quy ước", "luật nhà", "context", "skill", "skills", "convention", "conventions", "house rules"]);

    private static readonly JsonSerializerOptions Options = new(KnowledgeJson.Default.Options);

    public static AIFunction List(IContextReader reader) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, CancellationToken ct, string layer = "", string kind = "", int limit = 100) =>
        {
            if (ScopeOf(args) is not { } scope) return NoUser();
            var take = Math.Clamp(limit, 1, 200);
            var entries = await reader.ListAsync(scope, layer, kind, null, take + 1, ct);
            var items = new JsonArray([.. entries.Take(take).Select(e => (JsonNode?)new JsonObject
            {
                ["uri"] = e.Uri, ["kind"] = e.Kind, ["title"] = e.Title, ["summary"] = e.Summary, ["stale"] = e.Stale,
            })]);
            return Json(new JsonObject { ["items"] = items, ["more"] = entries.Count > take });
        },
        "context_list", "List working context items (skills, agents, hooks, rules, docs) the caller can read: uri, kind, title, summary. Filter by layer (shared|workspace|personal) and kind.",
        Options);

    public static AIFunction Get(IContextReader reader) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string uri, CancellationToken ct, int offset = 0, int length = 20000) =>
        {
            if (ScopeOf(args) is not { } scope) return NoUser();
            var document = await reader.GetAsync(scope, uri, ct);
            if (document is null) return Json(new JsonObject { ["error"] = "KNOWLEDGE_CONTEXT_NOT_FOUND: no context item " + uri });
            var text = document.Content;
            var start = Math.Clamp(offset, 0, text.Length);
            if (start > 0 && start < text.Length && char.IsLowSurrogate(text[start]) && char.IsHighSurrogate(text[start - 1])) start--;
            var end = ContextRules.SafeEnd(text, start + Math.Min(Math.Clamp(length, 1, 100_000), text.Length - start));
            if (end == start && start < text.Length) end = Math.Min(start + 2, text.Length);
            var count = end - start;
            return Json(new JsonObject
            {
                ["uri"] = document.Entry.Uri, ["title"] = document.Entry.Title, ["kind"] = document.Entry.Kind, ["version"] = document.Entry.Version,
                ["content"] = document.Content.Substring(start, count), ["truncated"] = start + count < document.Content.Length,
            });
        },
        "context_get", "Read one working context item by its context:// URI. Long items are cut: pass offset/length (characters) to read further.",
        Options);

    public static AIFunction Search(IContextReader reader) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string query, CancellationToken ct, int limit = 6) =>
        {
            if (ScopeOf(args) is not { } scope) return NoUser();
            var hits = await reader.SearchAsync(scope, query, Math.Clamp(limit, 1, ContextReader.MaxSearch), ct);
            var results = new JsonArray([.. hits.Select((h, i) => (JsonNode?)new JsonObject
            {
                ["n"] = i + 1, ["uri"] = h.Entry.Uri, ["title"] = h.Entry.Title, ["kind"] = h.Entry.Kind, ["score"] = Math.Round(h.Score, 3), ["snippet"] = h.Snippet,
            })]);
            return Json(new JsonObject { ["results"] = results });
        },
        "context_search", "Search the working context (skills, conventions, rules) by meaning. Returns URIs to read with context_get.",
        Options);

    private static ContextScope? ScopeOf(AIFunctionArguments args)
    {
        var scope = args.Context?.TryGetValue(ProviderScope.Key, out var v) == true && v is ProviderScope s ? s : ProviderScope.Instance;
        return scope.UserId is { } user ? new ContextScope(scope.WorkspaceId, user) : null;
    }

    private static JsonElement NoUser() => Json(new JsonObject { ["error"] = "context needs a signed-in user" });

    private static JsonElement Json(JsonObject o) => JsonDocument.Parse(o.ToJsonString()).RootElement.Clone();
}
