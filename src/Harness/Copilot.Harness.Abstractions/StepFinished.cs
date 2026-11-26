namespace Copilot.Harness;

/// <summary>A model call ended: tokens, latency and the model that answered (trace S-15, usage S-16).</summary>
public sealed record StepFinished(string RunId, long Seq, DateTimeOffset At, int Step, string Kind, long InputTokens, long OutputTokens, long DurationMs,
    string Model) : RunEvent(RunId, Seq, At);
