namespace Copilot.Modules.Knowledge.Connectors;

public sealed record ConnectorEntry(string ExternalId, string Name, string Version, Func<CancellationToken, Task<byte[]>> ReadAsync);
