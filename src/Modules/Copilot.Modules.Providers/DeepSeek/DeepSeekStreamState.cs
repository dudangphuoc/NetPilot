using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Providers.DeepSeek;

/// <summary>Folds chat.completion.chunk events: content → text, reasoning_content → reasoning, tool_calls assembled by
/// index and emitted once the stream ends, usage from the last chunk.</summary>
public sealed class DeepSeekStreamState
{
    private readonly SortedDictionary<int, (string Id, string Name, StringBuilder Args)> _calls = [];
    private string? _id;
    private string? _model;
    private UsageDetails? _usage;
    private ChatFinishReason? _finish;

    public IEnumerable<ChatResponseUpdate> Apply(JsonElement chunk)
    {
        _id ??= chunk.TryGetProperty("id", out var id) ? id.GetString() : null;
        _model ??= chunk.TryGetProperty("model", out var m) ? m.GetString() : null;
        if (chunk.TryGetProperty("usage", out var u) && u.ValueKind == JsonValueKind.Object) _usage = Usage(u);
        if (!chunk.TryGetProperty("choices", out var choices)) yield break;
        foreach (var choice in choices.EnumerateArray())
        {
            if (choice.TryGetProperty("finish_reason", out var f) && f.ValueKind == JsonValueKind.String) _finish = Finish(f.GetString()!);
            if (!choice.TryGetProperty("delta", out var delta)) continue;
            if (Text(delta, "reasoning_content") is { } r) yield return Update(new TextReasoningContent(r));
            if (Text(delta, "content") is { } t) yield return Update(new TextContent(t));
            if (delta.TryGetProperty("tool_calls", out var calls) && calls.ValueKind == JsonValueKind.Array) Collect(calls);
        }
    }

    public IEnumerable<ChatResponseUpdate> Final()
    {
        foreach (var (_, call) in _calls) yield return Update(new FunctionCallContent(call.Id, call.Name, Parse(call.Args)));
        var last = Update(new UsageContent(_usage ?? new UsageDetails()));
        last.FinishReason = _finish ?? (_calls.Count > 0 ? ChatFinishReason.ToolCalls : ChatFinishReason.Stop);
        yield return last;
    }

    private void Collect(JsonElement calls)
    {
        foreach (var c in calls.EnumerateArray())
        {
            var index = c.TryGetProperty("index", out var i) ? i.GetInt32() : _calls.Count;
            if (!_calls.TryGetValue(index, out var call)) call = ("", "", new StringBuilder());
            if (Text(c, "id") is { } id) call.Id = id;
            if (c.TryGetProperty("function", out var fn))
            {
                if (Text(fn, "name") is { } name) call.Name += name;
                if (Text(fn, "arguments") is { } args) call.Args.Append(args);
            }
            _calls[index] = call;
        }
    }

    private ChatResponseUpdate Update(AIContent content) =>
        new(ChatRole.Assistant, [content]) { MessageId = _id, ResponseId = _id, ModelId = _model };

    private static string? Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s ? s : null;

    private static UsageDetails Usage(JsonElement u)
    {
        long Get(string n) => u.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt64() : 0;
        return new UsageDetails
        {
            InputTokenCount = Get("prompt_tokens"), OutputTokenCount = Get("completion_tokens"), TotalTokenCount = Get("total_tokens"),
            CachedInputTokenCount = Get("prompt_cache_hit_tokens"),
        };
    }

    private static Dictionary<string, object?> Parse(StringBuilder json)
    {
        var args = new Dictionary<string, object?>();
        if (json.Length == 0) return args;
        using var doc = JsonDocument.Parse(json.ToString());
        foreach (var p in doc.RootElement.EnumerateObject()) args[p.Name] = p.Value.Clone();
        return args;
    }

    private static ChatFinishReason Finish(string reason) => reason switch
    {
        "tool_calls" => ChatFinishReason.ToolCalls,
        "length" => ChatFinishReason.Length,
        "content_filter" => ChatFinishReason.ContentFilter,
        _ => ChatFinishReason.Stop,
    };
}
