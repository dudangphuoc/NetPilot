namespace Copilot.Harness;

public sealed record ApprovalRequested(string RunId, long Seq, DateTimeOffset At, string ApprovalId, string CallId, string Tool, string ArgsJson, string Rule) : RunEvent(RunId, Seq, At);
