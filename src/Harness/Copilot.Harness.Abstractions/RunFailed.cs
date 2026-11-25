namespace Copilot.Harness;

public sealed record RunFailed(string RunId, long Seq, DateTimeOffset At, string Code, string Message) : RunEvent(RunId, Seq, At);
