namespace Copilot.Modules.Knowledge.Ingestion;

public sealed record StoreMove(Guid WorkspaceId, Guid CurrentId, Guid TargetId, Guid Lease);
