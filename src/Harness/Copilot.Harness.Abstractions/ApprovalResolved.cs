namespace Copilot.Harness;

public sealed record ApprovalResolved(string RunId, long Seq, DateTimeOffset At, string ApprovalId, bool Approved, string DecidedBy) : RunEvent(RunId, Seq, At);
