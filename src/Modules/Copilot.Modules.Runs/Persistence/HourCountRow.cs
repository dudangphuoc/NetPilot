namespace Copilot.Modules.Runs.Persistence;

public sealed record HourCountRow(DateTimeOffset Hour, int Runs);
