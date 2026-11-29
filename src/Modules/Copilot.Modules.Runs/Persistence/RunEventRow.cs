namespace Copilot.Modules.Runs.Persistence;

public sealed record RunEventRow(long Seq, DateTimeOffset At, string Type, string Payload);
