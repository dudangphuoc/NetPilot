namespace Copilot.Modules.Providers.Connectors;

public sealed record ConnectorInfo(string Kind, bool Available, Guid? ConnectionId, string Account);
