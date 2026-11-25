namespace Copilot.Harness;

/// <summary>A pending approval was approved or rejected.</summary>
public sealed record ApprovalResolved(string RunId, long Seq, DateTimeOffset At, string ApprovalId, bool Approved, string DecidedBy) : RunEvent(RunId, Seq, At);
