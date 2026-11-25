namespace Copilot.Harness;

public sealed record RunStarted(string RunId, long Seq, DateTimeOffset At, string ThreadId, string Agent) : RunEvent(RunId, Seq, At);
