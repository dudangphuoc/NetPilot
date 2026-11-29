namespace Copilot.Harness;

public sealed record NodeExited(string RunId, long Seq, DateTimeOffset At, string Node, string Outcome, long DurationMs) : RunEvent(RunId, Seq, At);
