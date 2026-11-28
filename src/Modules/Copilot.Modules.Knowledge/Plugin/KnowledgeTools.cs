using System.Text.Json;
using System.Text.Json.Nodes;
using Copilot.Harness;
using Copilot.Modules.Knowledge.Ingestion;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Knowledge.Plugin;

/// <summary>Plugin "knowledge" (C-31): search the workspace knowledge base and the conversation's attached documents
/// (vector + graph), results numbered for citation.</summary>
public static class KnowledgeTools
{
    public static readonly ToolPlugin Plugin = new("knowledge", "Tri thức & tài liệu",
        "Search the workspace knowledge base and documents attached to this conversation (semantic search + entity graph); cite sources as [n].",
        ["knowledge_*"], ["tài liệu", "quy định", "quy chế", "chính sách", "quy trình", "tri thức", "kho tri thức", "nội bộ", "hướng dẫn", "knowledge",
            "document", "documents", "policy", "trong file", "đính kèm", "📎", "tra cứu", "tác giả", "người làm ra", "ai tạo ra", "ai làm ra",
            "who made", "who built", "who created"]);

    public static AIFunction Search(KnowledgeSearch search) => AIFunctionFactory.Create(
        async (AIFunctionArguments args, string query, CancellationToken ct, int limit = 6) =>
        {
            var scope = args.Context?.TryGetValue(ProviderScope.Key, out var v) == true && v is ProviderScope s ? s : ProviderScope.Instance;
            if (scope.WorkspaceId is not { } ws) return Json(new JsonObject { ["error"] = "knowledge needs a workspace" });
            var (hits, related) = await search.SearchAsync(ws, scope.UserId, scope.ThreadId, query, limit, ct);
            var results = new JsonArray([.. hits.Select((h, i) => (JsonNode?)new JsonObject
            {
                ["n"] = i + 1, ["source"] = h.SourceName, ["chunk"] = h.Ordinal, ["score"] = Math.Round(h.Score, 3), ["text"] = h.Text,
            })]);
            var facts = new JsonArray([.. related.Select(r => (JsonNode?)$"{r[0]} —{r[1]}→ {r[2]}")]);
            return Json(new JsonObject { ["results"] = results, ["graph"] = facts, ["cite"] = "Cite facts from results as [n] (source name)." });
        },
        "knowledge_search", "Search the knowledge base and the documents attached to this conversation. Returns numbered passages to cite as [n] and related graph facts.",
        new JsonSerializerOptions(KnowledgeJson.Default.Options));

    private static JsonElement Json(JsonObject o) => JsonDocument.Parse(o.ToJsonString()).RootElement.Clone();
}
