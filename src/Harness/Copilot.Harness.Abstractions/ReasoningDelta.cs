namespace Copilot.Harness;

public sealed record ReasoningDelta(string RunId, long Seq, DateTimeOffset At, string MessageId, string Delta) : RunEvent(RunId, Seq, At);
