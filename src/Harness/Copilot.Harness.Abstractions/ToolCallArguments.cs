namespace Copilot.Harness;

public sealed record ToolCallArguments(string RunId, long Seq, DateTimeOffset At, string CallId, string ArgsJson) : RunEvent(RunId, Seq, At);
