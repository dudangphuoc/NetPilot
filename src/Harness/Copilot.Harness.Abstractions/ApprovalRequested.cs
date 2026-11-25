namespace Copilot.Harness;

/// <summary>A tool call waits for a human decision; the run is suspended until it is resolved.</summary>
public sealed record ApprovalRequested(string RunId, long Seq, DateTimeOffset At, string ApprovalId, string CallId, string Tool, string ArgsJson, string Rule) : RunEvent(RunId, Seq, At);
