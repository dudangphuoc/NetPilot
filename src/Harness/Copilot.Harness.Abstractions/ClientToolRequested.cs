namespace Copilot.Harness;

/// <summary>A client-side tool must run in the caller (widget); the run waits for its result.</summary>
public sealed record ClientToolRequested(string RunId, long Seq, DateTimeOffset At, string CallId, string Tool, string ArgsJson) : RunEvent(RunId, Seq, At);
