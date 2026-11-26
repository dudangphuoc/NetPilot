namespace Copilot.Modules.Providers.Connectors;

/// <summary>A connector card: available on this server, connected as which account.</summary>
public sealed record ConnectorInfo(string Kind, bool Available, Guid? ConnectionId, string Account);
