namespace Copilot.Harness;

public sealed record RunFinished(string RunId, long Seq, DateTimeOffset At, string Reason, long InputTokens, long OutputTokens) : RunEvent(RunId, Seq, At);
