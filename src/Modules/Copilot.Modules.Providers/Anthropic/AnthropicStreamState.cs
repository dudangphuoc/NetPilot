using System.Text;
using System.Text.Json;
using Copilot.Harness;
using Microsoft.Extensions.AI;

namespace Copilot.Modules.Providers.Anthropic;

/// <summary>Folds Messages API stream events into MEAI updates: text deltas as they come, a tool call when its
/// block stops (arguments complete), usage at the end.</summary>
public sealed class AnthropicStreamState
{
    private readonly Dictionary<int, (string Id, string Name, StringBuilder Json)> _tools = [];
    private string? _messageId;
    private string? _model;
    private long _input;
    private long _output;
    private ChatFinishReason? _finish;

    public ChatResponseUpdate? Apply(JsonElement e)
    {
        switch (e.GetProperty("type").GetString())
        {
            case "message_start":
                var message = e.GetProperty("message");
                _messageId = message.GetProperty("id").GetString();
                _model = message.TryGetProperty("model", out var m) ? m.GetString() : null;
                if (message.TryGetProperty("usage", out var u) && u.TryGetProperty("input_tokens", out var it)) _input = it.GetInt64();
                return null;
            case "content_block_start":
                var block = e.GetProperty("content_block");
                if (block.GetProperty("type").GetString() == "tool_use")
                    _tools[e.GetProperty("index").GetInt32()] = (block.GetProperty("id").GetString()!, block.GetProperty("name").GetString()!, new StringBuilder());
                return null;
            case "content_block_delta":
                return Delta(e.GetProperty("index").GetInt32(), e.GetProperty("delta"));
            case "content_block_stop":
                return _tools.Remove(e.GetProperty("index").GetInt32(), out var tool) ? Update(new FunctionCallContent(tool.Id, tool.Name, Parse(tool.Json))) : null;
            case "message_delta":
                if (e.GetProperty("delta").TryGetProperty("stop_reason", out var stop) && stop.ValueKind == JsonValueKind.String) _finish = Finish(stop.GetString()!);
                if (e.TryGetProperty("usage", out var mu) && mu.TryGetProperty("output_tokens", out var ot)) _output = ot.GetInt64();
                return null;
            case "error":
                var error = e.GetProperty("error");
                var kind = error.GetProperty("type").GetString();
                throw new ProviderException(kind == "overloaded_error" ? ProviderCodes.Unavailable : ProviderCodes.BadResponse,
                    $"Anthropic stream error {kind}: {error.GetProperty("message").GetString()}");
            default:
                return null;
        }
    }

    public ChatResponseUpdate Final()
    {
        var update = Update(new UsageContent(new UsageDetails { InputTokenCount = _input, OutputTokenCount = _output, TotalTokenCount = _input + _output }));
        update.FinishReason = _finish;
        return update;
    }

    private ChatResponseUpdate? Delta(int index, JsonElement delta)
    {
        switch (delta.GetProperty("type").GetString())
        {
            case "text_delta":
                return Update(new TextContent(delta.GetProperty("text").GetString()));
            case "input_json_delta" when _tools.TryGetValue(index, out var tool):
                tool.Json.Append(delta.GetProperty("partial_json").GetString());
                return null;
            default:
                return null;
        }
    }

    private ChatResponseUpdate Update(AIContent content) =>
        new(ChatRole.Assistant, [content]) { MessageId = _messageId, ResponseId = _messageId, ModelId = _model };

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
        "tool_use" => ChatFinishReason.ToolCalls,
        "max_tokens" => ChatFinishReason.Length,
        "refusal" => ChatFinishReason.ContentFilter,
        _ => ChatFinishReason.Stop,
    };
}
