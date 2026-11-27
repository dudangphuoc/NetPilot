namespace Copilot.Modules.Runs.Persistence;

/// <summary>Runs started in one hour.</summary>
public sealed record HourCountRow(DateTimeOffset Hour, int Runs);
