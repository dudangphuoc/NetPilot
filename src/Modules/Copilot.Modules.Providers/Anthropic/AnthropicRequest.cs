using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Providers.Anthropic;

/// <summary>MEAI messages → Messages API body: system text apart, tool results as user tool_result blocks,
/// consecutive same-role turns merged (the API wants user/assistant alternation).</summary>
public static class AnthropicRequest
{
    public static JsonObject Build(IEnumerable<ChatMessage> messages, ChatOptions? options, string defaultModel)
    {
        var system = new List<string>();
        var turns = new JsonArray();
        string? lastRole = null;
        JsonArray? lastContent = null;
        foreach (var m in messages)
        {
            if (m.Role == ChatRole.System) { system.Add(m.Text); continue; }
            var role = m.Role == ChatRole.Assistant ? "assistant" : "user";
            var blocks = Blocks(m);
            if (blocks.Count == 0) continue;
            if (role == lastRole && lastContent is not null) { foreach (var b in blocks) lastContent.Add((JsonNode?)b); continue; }
            lastContent = [.. blocks];
            turns.Add((JsonNode?)new JsonObject { ["role"] = role, ["content"] = lastContent });
            lastRole = role;
        }
        var body = new JsonObject
        {
            ["model"] = options?.ModelId ?? defaultModel,
            ["max_tokens"] = options?.MaxOutputTokens ?? 4096,
            ["stream"] = true,
            ["messages"] = turns,
        };
        if (system.Count > 0) body["system"] = string.Join("\n\n", system);
        if (options?.Temperature is { } t) body["temperature"] = t;
        if (Tools(options) is { Count: > 0 } tools) body["tools"] = tools;
        return body;
    }

    private static List<JsonNode> Blocks(ChatMessage m)
    {
        var blocks = new List<JsonNode>();
        foreach (var c in m.Contents)
        {
            switch (c)
            {
                case TextContent { Text.Length: > 0 } t:
                    blocks.Add(new JsonObject { ["type"] = "text", ["text"] = t.Text });
                    break;
                case FunctionCallContent call:
                    blocks.Add(new JsonObject { ["type"] = "tool_use", ["id"] = call.CallId, ["name"] = call.Name, ["input"] = Arguments(call.Arguments) });
                    break;
                case FunctionResultContent result:
                    blocks.Add(new JsonObject
                    {
                        ["type"] = "tool_result", ["tool_use_id"] = result.CallId, ["content"] = ResultText(result.Result),
                        ["is_error"] = result.Exception is not null,
                    });
                    break;
            }
        }
        return blocks;
    }

    private static JsonArray? Tools(ChatOptions? options)
    {
        if (options?.Tools is not { Count: > 0 } tools) return null;
        var array = new JsonArray();
        foreach (var tool in tools.OfType<AIFunctionDeclaration>())
            array.Add((JsonNode?)new JsonObject { ["name"] = tool.Name, ["description"] = tool.Description, ["input_schema"] = JsonNode.Parse(tool.JsonSchema.GetRawText()) });
        return array;
    }

    private static JsonObject Arguments(IDictionary<string, object?>? args)
    {
        var o = new JsonObject();
        if (args is null) return o;
        foreach (var (key, value) in args) o[key] = ToNode(value);
        return o;
    }

    private static JsonNode? ToNode(object? value) => value switch
    {
        null => null,
        JsonElement e => JsonNode.Parse(e.GetRawText()),
        JsonNode n => n.DeepClone(),
        string s => s,
        bool b => b,
        int i => i,
        long l => l,
        double d => d,
        _ => value.ToString(),
    };

    private static string ResultText(object? result) => result switch
    {
        null => "",
        string s => s,
        JsonElement e => e.GetRawText(),
        JsonNode n => n.ToJsonString(),
        _ => result.ToString() ?? "",
    };
}
