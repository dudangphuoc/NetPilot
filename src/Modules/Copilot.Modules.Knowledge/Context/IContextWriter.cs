using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Context;

public interface IContextWriter
{
    Task RequireTargetAsync(Guid packId, Guid workspaceId, string connectorScope, Guid? ownerUserId, CancellationToken ct);
    Task<IReadOnlyList<ConnectorSourceRow>> ConnectorItemsAsync(Guid packId, Guid connectorId, int limit, CancellationToken ct);
    Task<DocumentSync> SyncAsync(Guid packId, Guid connectorId, Guid actorId, ConnectorDocument document, ConnectorSourceRow? existing, CancellationToken ct);
    Task<bool> DeleteAsync(Guid packId, Guid connectorId, Guid itemId, CancellationToken ct);
    Task<int> DetachAsync(Guid packId, Guid connectorId, CancellationToken ct);
}
