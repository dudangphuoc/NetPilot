using System.Text.Json.Nodes;
using Copilot.Modules.Knowledge.Context;

namespace Copilot.Channels.Connect.Mcp;

public static class McpPrompts
{
    public const int MaxPrompts = 500;

    public const string TaskArgument = "task";

    public static async Task<JsonObject> ListAsync(JsonNode id, McpContextAccess? context, CancellationToken ct)
    {
        var list = new JsonArray();
        foreach (var prompt in context is null ? [] : (await context.Reader.PromptsAsync(context.Scope, ct)).Take(MaxPrompts))
            list.Add((JsonNode)new JsonObject
            {
                ["name"] = prompt.Name,
                ["title"] = prompt.Title,
                ["description"] = prompt.Description,
                ["arguments"] = new JsonArray(new JsonObject
                {
                    ["name"] = TaskArgument, ["description"] = "What to apply the skill to (optional).", ["required"] = false,
                }),
            });
        return McpRpc.Result(id, new JsonObject { ["prompts"] = list });
    }

    public static async Task<JsonObject> GetAsync(JsonNode id, McpContextAccess? context, JsonObject? p, CancellationToken ct)
    {
        if (p?["name"] is not JsonValue v || !v.TryGetValue<string>(out var name) || name.Length == 0)
            return McpRpc.Error(id, -32602, "Invalid params: name must be a string");
        if (p["arguments"] is not (null or JsonObject)) return McpRpc.Error(id, -32602, "Invalid params: arguments must be an object");
        var prompt = context is null ? null : (await context.Reader.PromptsAsync(context.Scope, ct)).Take(MaxPrompts).FirstOrDefault(x => x.Name == name);
        var document = prompt is null ? null : await context!.Reader.GetAsync(context.Scope, prompt.Uri, ct);
        if (prompt is null || document is null) return McpRpc.Error(id, -32602, $"KNOWLEDGE_CONTEXT_NOT_FOUND: no prompt named {name}");
        var task = (p["arguments"] as JsonObject)?[TaskArgument] is JsonValue t && t.TryGetValue<string>(out var s) ? s.Trim() : "";
        var text = task.Length > 0 ? document.Content + "\n\nTask: " + task : document.Content;
        return McpRpc.Result(id, new JsonObject
        {
            ["description"] = prompt.Description,
            ["messages"] = new JsonArray(new JsonObject
            {
                ["role"] = "user", ["content"] = new JsonObject { ["type"] = "text", ["text"] = text },
            }),
        });
    }
}
