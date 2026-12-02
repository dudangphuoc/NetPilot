namespace Copilot.Modules.Knowledge.Connectors;

public sealed record ConnectorClaim(Guid WorkspaceId, Guid ConnectorId, Guid Lease, Guid RunId);
