using System.Text.Json.Nodes;
using Copilot.Modules.Knowledge.Context;

namespace Copilot.Channels.Connect.Mcp;

public static class McpResources
{
    public const int PageSize = 100;

    public const int NotFoundCode = -32002;

    public const string MimeType = "text/markdown";

    public static async Task<JsonObject> ListAsync(JsonNode id, McpContextAccess? context, JsonObject? p, CancellationToken ct)
    {
        string? cursor = null;
        if (p?["cursor"] is { } node)
        {
            if (node is not JsonValue v || !v.TryGetValue<string>(out var s)) return McpRpc.Error(id, -32602, "Invalid params: cursor must be a string");
            cursor = s.Length > 0 ? s : null;
        }
        var list = new JsonArray();
        var result = new JsonObject { ["resources"] = list };
        if (context is null) return McpRpc.Result(id, result);
        var entries = await context.Reader.ListAsync(context.Scope, null, null, cursor, PageSize + 1, ct);
        foreach (var e in entries.Take(PageSize))
            list.Add((JsonNode)new JsonObject { ["uri"] = e.Uri, ["name"] = e.Title, ["description"] = e.Summary, ["mimeType"] = MimeType });
        if (entries.Count > PageSize) result["nextCursor"] = entries[PageSize - 1].Uri;
        return McpRpc.Result(id, result);
    }

    public static async Task<JsonObject> ReadAsync(JsonNode id, McpContextAccess? context, JsonObject? p, CancellationToken ct)
    {
        if (p?["uri"] is not JsonValue v || !v.TryGetValue<string>(out var uri) || uri.Length == 0)
            return McpRpc.Error(id, -32602, "Invalid params: uri must be a string");
        var document = context is not null && ContextUri.TryParse(uri, out _, out _, out _) ? await context.Reader.GetAsync(context.Scope, uri, ct) : null;
        if (document is null) return McpRpc.Error(id, NotFoundCode, $"KNOWLEDGE_CONTEXT_NOT_FOUND: no readable context resource {uri}");
        return McpRpc.Result(id, new JsonObject
        {
            ["contents"] = new JsonArray(new JsonObject { ["uri"] = document.Entry.Uri, ["mimeType"] = MimeType, ["text"] = document.Content }),
        });
    }

    public static JsonObject Templates(JsonNode id)
    {
        var list = new JsonArray();
        foreach (var layer in ContextLayers.All)
            list.Add((JsonNode)new JsonObject
            {
                ["uriTemplate"] = ContextUri.Scheme + layer + "/{pack}/{path}",
                ["name"] = layer + " context",
                ["description"] = $"Item of a {layer} context pack (skills, agents, hooks, rules, docs).",
                ["mimeType"] = MimeType,
            });
        return McpRpc.Result(id, new JsonObject { ["resourceTemplates"] = list });
    }
}
