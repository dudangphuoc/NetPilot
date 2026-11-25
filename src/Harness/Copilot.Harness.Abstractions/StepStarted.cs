namespace Copilot.Harness;

/// <summary>A step begins: a model call ("model") or the tool calls it produced ("tools").</summary>
public sealed record StepStarted(string RunId, long Seq, DateTimeOffset At, int Step, string Kind) : RunEvent(RunId, Seq, At);
