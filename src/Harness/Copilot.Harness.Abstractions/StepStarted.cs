namespace Copilot.Harness;

public sealed record StepStarted(string RunId, long Seq, DateTimeOffset At, int Step, string Kind) : RunEvent(RunId, Seq, At);
