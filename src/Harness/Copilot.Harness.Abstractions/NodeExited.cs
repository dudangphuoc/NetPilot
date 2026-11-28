namespace Copilot.Harness;

/// <summary>A node of the run graph ends (C-51) with what it decided or did, and how long it took.</summary>
public sealed record NodeExited(string RunId, long Seq, DateTimeOffset At, string Node, string Outcome, long DurationMs) : RunEvent(RunId, Seq, At);
