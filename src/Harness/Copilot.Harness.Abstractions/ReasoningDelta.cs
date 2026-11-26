namespace Copilot.Harness;

/// <summary>Model reasoning streamed apart from the answer; shown folded, never stored in the thread.</summary>
public sealed record ReasoningDelta(string RunId, long Seq, DateTimeOffset At, string MessageId, string Delta) : RunEvent(RunId, Seq, At);
