namespace Copilot.Harness;

public sealed record ToolCallCompleted(string RunId, long Seq, DateTimeOffset At, string CallId, string ResultJson, bool IsError) : RunEvent(RunId, Seq, At);
