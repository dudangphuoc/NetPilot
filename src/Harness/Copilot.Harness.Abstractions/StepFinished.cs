namespace Copilot.Harness;

public sealed record StepFinished(string RunId, long Seq, DateTimeOffset At, int Step, string Kind, long InputTokens, long OutputTokens, long DurationMs,
    string Model) : RunEvent(RunId, Seq, At)
{
    public long SystemChars { get; init; }
    public long SummaryChars { get; init; }
    public long ToolChars { get; init; }
    public long MessageChars { get; init; }

    public long CostMicros { get; init; }
}
