namespace Copilot.Harness;

public abstract record RunEvent(string RunId, long Seq, DateTimeOffset At);
