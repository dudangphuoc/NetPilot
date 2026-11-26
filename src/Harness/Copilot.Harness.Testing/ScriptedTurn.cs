using Microsoft.Extensions.AI;

namespace Copilot.Harness.Testing;

/// <summary>One scripted model answer: text chunks and/or tool calls, with fixed token usage.</summary>
public sealed record ScriptedTurn(IReadOnlyList<string> Text, IReadOnlyList<FunctionCallContent> Calls, int InputTokens = 10, int OutputTokens = 5, long CostMicros = 0)
{
    public static ScriptedTurn Say(params string[] chunks) => new(chunks, []);

    public static ScriptedTurn Call(string tool, string callId, IDictionary<string, object?>? args = null) =>
        new([], [new FunctionCallContent(callId, tool, args ?? new Dictionary<string, object?>())]);

    public static ScriptedTurn CallMany(params FunctionCallContent[] calls) => new([], calls);
}
