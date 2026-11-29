namespace Copilot.Harness;

public sealed record NodeEntered(string RunId, long Seq, DateTimeOffset At, string Node, string Detail) : RunEvent(RunId, Seq, At);
