using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Copilot.Harness.Testing;

/// <summary>Deterministic IChatClient for scenarios and CI evals (C-15); records every request.</summary>
public sealed class ScriptedChatClient(params ScriptedTurn[] turns) : IChatClient
{
    private readonly Queue<ScriptedTurn> _turns = new(turns);

    public List<(List<ChatMessage> Messages, ChatOptions? Options)> Requests { get; } = [];

    public Exception? FailNext { get; set; }

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        List<ChatResponseUpdate> updates = [];
        await foreach (var u in GetStreamingResponseAsync(messages, options, cancellationToken)) updates.Add(u);
        return updates.ToChatResponse();
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Requests.Add(([.. messages], options));
        if (FailNext is { } failure)
        {
            FailNext = null;
            throw failure;
        }
        var turn = _turns.Count > 0 ? _turns.Dequeue() : ScriptedTurn.Say("(script exhausted)");
        await Task.Yield();
        foreach (var chunk in turn.Text) yield return new ChatResponseUpdate(ChatRole.Assistant, chunk);
        foreach (var call in turn.Calls) yield return new ChatResponseUpdate(ChatRole.Assistant, [call]);
        var usage = new UsageDetails { InputTokenCount = turn.InputTokens, OutputTokenCount = turn.OutputTokens };
        if (turn.CostMicros > 0) usage.AdditionalCounts = new() { [UsageCounts.CostMicros] = turn.CostMicros };
        yield return new ChatResponseUpdate(ChatRole.Assistant, [new UsageContent(usage)]);
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}
