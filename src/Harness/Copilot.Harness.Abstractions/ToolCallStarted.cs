namespace Copilot.Harness;

public sealed record ToolCallStarted(string RunId, long Seq, DateTimeOffset At, string CallId, string Tool) : RunEvent(RunId, Seq, At);
