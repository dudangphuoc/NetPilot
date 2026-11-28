namespace Copilot.Harness;

/// <summary>A node of the run graph starts (C-51): route (which tools the question needs), work (the tool loop), check
/// (a required tool was not called: one retry). Detail: what the node works with.</summary>
public sealed record NodeEntered(string RunId, long Seq, DateTimeOffset At, string Node, string Detail) : RunEvent(RunId, Seq, At);
