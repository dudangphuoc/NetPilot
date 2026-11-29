namespace Copilot.Harness;

public sealed record ClientToolRequested(string RunId, long Seq, DateTimeOffset At, string CallId, string Tool, string ArgsJson) : RunEvent(RunId, Seq, At);
