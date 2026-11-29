namespace Copilot.Harness;

public sealed record TextDelta(string RunId, long Seq, DateTimeOffset At, string MessageId, string Delta) : RunEvent(RunId, Seq, At);
