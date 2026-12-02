namespace Copilot.Modules.Knowledge.Commands;

public sealed record ConnectorTest(bool Ok, string Message, List<string> Sample, List<DateTimeOffset> NextRuns);
