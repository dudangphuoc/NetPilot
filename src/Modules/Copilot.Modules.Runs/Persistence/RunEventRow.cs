namespace Copilot.Modules.Runs.Persistence;

/// <summary>One stored run event: type is the RunEvent class name, payload its JSON.</summary>
public sealed record RunEventRow(long Seq, DateTimeOffset At, string Type, string Payload);
