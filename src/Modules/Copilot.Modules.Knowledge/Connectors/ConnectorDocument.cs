namespace Copilot.Modules.Knowledge.Connectors;

public sealed record ConnectorDocument(string ExternalId, string Name, string MediaType, string Version, Func<CancellationToken, Task<byte[]>> ReadAsync);
