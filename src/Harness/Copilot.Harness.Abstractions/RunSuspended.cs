namespace Copilot.Harness;

/// <summary>The run stopped and can be resumed: reason awaiting_approval or awaiting_client.</summary>
public sealed record RunSuspended(string RunId, long Seq, DateTimeOffset At, string Reason, int PendingCount) : RunEvent(RunId, Seq, At);
