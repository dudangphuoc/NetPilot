namespace Copilot.Harness;

public sealed record RunSuspended(string RunId, long Seq, DateTimeOffset At, string Reason, int PendingCount) : RunEvent(RunId, Seq, At);
