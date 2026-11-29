using Microsoft.Extensions.AI;

namespace Copilot.Harness.Testing;

public sealed record ScriptedTurn(IReadOnlyList<string> Text, IReadOnlyList<FunctionCallContent> Calls, int InputTokens = 10, int OutputTokens = 5, long CostMicros = 0)
{
    public static ScriptedTurn Say(params string[] chunks) => new(chunks, []);

    public static ScriptedTurn Call(string tool, string callId, IDictionary<string, object?>? args = null) =>
        new([], [new FunctionCallContent(callId, tool, args ?? new Dictionary<string, object?>())]);

    public static ScriptedTurn CallMany(params FunctionCallContent[] calls) => new([], calls);
}
