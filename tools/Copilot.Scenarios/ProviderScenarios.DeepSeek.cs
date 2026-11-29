using System.Text.Json;
using Copilot.Modules.Providers.DeepSeek;
using Microsoft.Extensions.AI;

namespace Copilot.Scenarios;

public static partial class ProviderScenarios
{
    private static Task<string?> DeepSeekRoundTrip()
    {
        var history = new List<ChatMessage>
        {
            new(ChatRole.User, "time?"),
            new(ChatRole.Assistant, [new TextReasoningContent("need the clock"), new FunctionCallContent("c1", "get_utc_now", new Dictionary<string, object?>())]),
            new(ChatRole.Tool, [new FunctionResultContent("c1", "12:00")]),
        };
        var tool = AIFunctionFactory.CreateDeclaration("get_utc_now", "clock", JsonDocument.Parse("""{"type":"object","properties":{}}""").RootElement);
        var body = DeepSeekRequest.Build(history, new ChatOptions { Tools = [tool] }, "deepseek-flash");
        var turns = body["messages"]!.AsArray();
        var state = new DeepSeekStreamState();
        var updates = new List<ChatResponseUpdate>();
        foreach (var chunk in (string[])[
            """{"id":"x","choices":[{"delta":{"reasoning_content":"think"}}]}""",
            """{"id":"x","choices":[{"delta":{"tool_calls":[{"index":0,"id":"c2","function":{"name":"get_utc_now","arguments":"{}"}}]},"finish_reason":"tool_calls"}],"usage":{"prompt_tokens":5,"completion_tokens":2,"total_tokens":7}}"""])
            updates.AddRange(state.Apply(JsonDocument.Parse(chunk).RootElement));
        updates.AddRange(state.Final());
        return Task.FromResult(
            Expect(turns[1]!["reasoning_content"]?.GetValue<string>() == "need the clock", "reasoning_content not sent back")
            ?? Expect(turns[2]!["role"]!.GetValue<string>() == "tool" && turns[2]!["tool_call_id"]!.GetValue<string>() == "c1", "tool result shape")
            ?? Expect(body["tools"]!.AsArray().Count == 1, "tools")
            ?? Expect(updates.SelectMany(u => u.Contents).OfType<FunctionCallContent>().SingleOrDefault()?.CallId == "c2", "tool call not assembled")
            ?? Expect(updates.SelectMany(u => u.Contents).OfType<TextReasoningContent>().Any(), "reasoning not streamed"));
    }
}
