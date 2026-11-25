namespace Copilot.Harness;

/// <summary>One event of a run; channels map it 1:1 to proto AgentEvent.</summary>
public abstract record RunEvent(string RunId, long Seq, DateTimeOffset At);
