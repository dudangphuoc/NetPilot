using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Providers.DeepSeek;

/// <summary>MEAI messages → DeepSeek chat completions body. Assistant turns carry reasoning_content back (required by
/// the API whenever tools are present), tool results become role=tool messages, images become data-URI parts.</summary>
public static class DeepSeekRequest
{
    public static JsonObject Build(IEnumerable<ChatMessage> messages, ChatOptions? options, string defaultModel)
    {
        var turns = new JsonArray();
        foreach (var m in messages)
            foreach (var node in Turns(m)) turns.Add((JsonNode?)node);
        var body = new JsonObject
        {
            ["model"] = options?.ModelId ?? defaultModel,
            ["stream"] = true,
            ["stream_options"] = new JsonObject { ["include_usage"] = true },
            ["messages"] = turns,
        };
        if (options?.MaxOutputTokens is { } max) body["max_tokens"] = max;
        if (options?.Temperature is { } t) body["temperature"] = t;
        if (options?.AdditionalProperties?.TryGetValue("reasoning_effort", out var effort) == true && effort is string e) body["reasoning_effort"] = e;
        if (Tools(options) is { Count: > 0 } tools) body["tools"] = tools;
        return body;
    }

    private static IEnumerable<JsonObject> Turns(ChatMessage m)
    {
        if (m.Role == ChatRole.System) return [new JsonObject { ["role"] = "system", ["content"] = m.Text }];
        if (m.Role == ChatRole.Assistant) return [Assistant(m)];
        var results = m.Contents.OfType<FunctionResultContent>()
            .Select(r => new JsonObject { ["role"] = "tool", ["tool_call_id"] = r.CallId, ["content"] = ResultText(r.Result) }).ToList();
        var rest = m.Contents.Where(c => c is not FunctionResultContent).ToList();
        if (rest.Count > 0) results.Add(new JsonObject { ["role"] = "user", ["content"] = UserContent(rest) });
        return results;
    }

    private static JsonObject Assistant(ChatMessage m)
    {
        var turn = new JsonObject { ["role"] = "assistant", ["content"] = string.Concat(m.Contents.OfType<TextContent>().Select(t => t.Text)) };
        var reasoning = string.Concat(m.Contents.OfType<TextReasoningContent>().Select(r => r.Text));
        if (reasoning.Length > 0) turn["reasoning_content"] = reasoning;
        var calls = new JsonArray();
        foreach (var call in m.Contents.OfType<FunctionCallContent>())
            calls.Add((JsonNode?)new JsonObject
            {
                ["id"] = call.CallId, ["type"] = "function",
                ["function"] = new JsonObject { ["name"] = call.Name, ["arguments"] = Arguments(call.Arguments).ToJsonString() },
            });
        if (calls.Count > 0) turn["tool_calls"] = calls;
        return turn;
    }

    private static JsonNode UserContent(List<AIContent> contents)
    {
        if (contents.All(c => c is TextContent)) return string.Concat(contents.OfType<TextContent>().Select(t => t.Text));
        var parts = new JsonArray();
        foreach (var c in contents)
        {
            if (c is TextContent t) parts.Add((JsonNode?)new JsonObject { ["type"] = "text", ["text"] = t.Text });
            else if (c is DataContent { MediaType: var mt } d && mt.StartsWith("image/", StringComparison.Ordinal))
                parts.Add((JsonNode?)new JsonObject { ["type"] = "image_url", ["image_url"] = new JsonObject { ["url"] = d.Uri } });
        }
        return parts;
    }

    private static JsonArray? Tools(ChatOptions? options)
    {
        if (options?.Tools is not { Count: > 0 } tools) return null;
        var array = new JsonArray();
        foreach (var tool in tools.OfType<AIFunctionDeclaration>())
            array.Add((JsonNode?)new JsonObject
            {
                ["type"] = "function",
                ["function"] = new JsonObject { ["name"] = tool.Name, ["description"] = tool.Description, ["parameters"] = JsonNode.Parse(tool.JsonSchema.GetRawText()) },
            });
        return array;
    }

    private static JsonObject Arguments(IDictionary<string, object?>? args)
    {
        var o = new JsonObject();
        if (args is null) return o;
        foreach (var (key, value) in args) o[key] = value is JsonElement e ? JsonNode.Parse(e.GetRawText()) : value is null ? null : JsonValue.Create(value.ToString());
        return o;
    }

    private static string ResultText(object? result) => result switch
    {
        null => "",
        string s => s,
        JsonElement e => e.GetRawText(),
        JsonNode n => n.ToJsonString(),
        _ => result.ToString() ?? "",
    };
}
