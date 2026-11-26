namespace Copilot.Harness;

/// <summary>A model call ended: tokens, latency, the model that answered (trace S-15, usage S-16) and the request's
/// characters by part (system, summary, tools, messages) for the Chatbox context view.</summary>
public sealed record StepFinished(string RunId, long Seq, DateTimeOffset At, int Step, string Kind, long InputTokens, long OutputTokens, long DurationMs,
    string Model) : RunEvent(RunId, Seq, At)
{
    public long SystemChars { get; init; }
    public long SummaryChars { get; init; }
    public long ToolChars { get; init; }
    public long MessageChars { get; init; }

    /// <summary>Cost of this call in micro-USD (0 when the model has no price, C-34).</summary>
    public long CostMicros { get; init; }
}
