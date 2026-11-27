using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;
using V1 = Copilot.Contracts.Connector.V1;

namespace Copilot.Modules.Providers.Connectors;

/// <summary>MEAI messages ↔ connector requests. Trailing tool results whose call ids name a paused session continue it;
/// otherwise the whole conversation (tool calls and results included, as text) starts a new session.</summary>
public static class ConnectorRequests
{
    public static V1.ChatRequest Fresh(IEnumerable<ChatMessage> messages, ChatOptions? options, string token, string model)
    {
        var request = Base(options, token, model);
        var system = new List<string>();
        if (options?.Instructions is { Length: > 0 } instructions) system.Add(instructions);
        foreach (var m in messages)
        {
            if (m.Role == ChatRole.System) { system.Add(m.Text); continue; }
            foreach (var turn in Turns(m)) request.Turns.Add(turn);
        }
        request.System = string.Join("\n\n", system);
        return request;
    }

    /// <summary>A continuation when the history ends with results of one paused session's calls, else null.</summary>
    public static V1.ChatRequest? Continuation(IList<ChatMessage> messages, ChatOptions? options, string token, string model)
    {
        var results = messages.Reverse().TakeWhile(m => m.Role == ChatRole.Tool).SelectMany(m => m.Contents.OfType<FunctionResultContent>()).ToList();
        var sessions = results.Select(r => r.CallId.Split('/')[0]).Distinct().ToList();
        if (results.Count == 0 || sessions.Count != 1 || !sessions[0].StartsWith("cx", StringComparison.Ordinal)) return null;
        var request = Base(options, token, model);
        request.ContinuationId = sessions[0];
        request.ToolResults.AddRange(results.Select(r => new V1.ToolResult { CallId = r.CallId, ResultJson = Json(r.Result) }));
        return request;
    }

    public static FunctionCallContent Call(V1.ToolCall call)
    {
        using var doc = JsonDocument.Parse(call.ArgumentsJson.Length > 0 ? call.ArgumentsJson : "{}");
        var args = doc.RootElement.ValueKind == JsonValueKind.Object
            ? doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => (object?)p.Value.Clone())
            : [];
        return new FunctionCallContent(call.CallId, call.Name, args);
    }

    private static V1.ChatRequest Base(ChatOptions? options, string token, string model)
    {
        var request = new V1.ChatRequest { GithubToken = token, Model = options?.ModelId is { Length: > 0 } picked ? picked : model };
        foreach (var tool in options?.Tools?.OfType<AIFunctionDeclaration>() ?? [])
            request.Tools.Add(new V1.ToolDeclaration { Name = tool.Name, Description = tool.Description, ParametersJson = tool.JsonSchema.GetRawText() });
        return request;
    }

    private static IEnumerable<V1.Turn> Turns(ChatMessage m)
    {
        if ((m.Role == ChatRole.User || m.Role == ChatRole.Assistant) && m.Text.Length > 0)
            yield return new V1.Turn { Role = m.Role == ChatRole.User ? "user" : "assistant", Text = m.Text };
        foreach (var call in m.Contents.OfType<FunctionCallContent>())
            yield return new V1.Turn { Role = "assistant", Text = $"[called tool {call.Name} {JsonArgs(call.Arguments)}]" };
        foreach (var result in m.Contents.OfType<FunctionResultContent>())
            yield return new V1.Turn { Role = "tool", Text = Json(result.Result) };
    }

    private static string JsonArgs(IDictionary<string, object?>? args)
    {
        var node = new JsonObject();
        foreach (var (k, v) in args ?? new Dictionary<string, object?>()) node[k] = Node(v);
        return node.ToJsonString();
    }

    /// <summary>A tool result as JSON text without reflection (JsonElement / JsonNode / string / primitives).</summary>
    public static string Json(object? value) => Node(value)?.ToJsonString() ?? "null";

    private static JsonNode? Node(object? value) => value switch
    {
        null => null,
        JsonElement e => JsonNode.Parse(e.GetRawText()),
        JsonNode n => n.DeepClone(),
        string s => JsonValue.Create(s),
        bool b => JsonValue.Create(b),
        int i => JsonValue.Create(i),
        long l => JsonValue.Create(l),
        double d => JsonValue.Create(d),
        decimal m => JsonValue.Create(m),
        _ => JsonValue.Create(value.ToString()),
    };
}
