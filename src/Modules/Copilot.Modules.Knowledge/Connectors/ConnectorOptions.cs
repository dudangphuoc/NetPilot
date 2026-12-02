namespace Copilot.Modules.Knowledge.Connectors;

public sealed record ConnectorOptions(int Workers, int WorkspaceConcurrency, int MaxDocuments, int MinIntervalMinutes, TimeSpan RunTimeout, ConnectorLimits Limits);
