using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

public static class PushConnector
{
    public static async Task<ConnectorRow> LoadAsync(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth, Guid workspaceId, Guid id, CancellationToken ct)
    {
        var connector = await ConnectorAccess.LoadAsync(db, user, auth, workspaceId, id, ct);
        return connector.Kind == ConnectorKinds.Push ? connector
            : throw new InvalidArgumentException("VALIDATION_FAILED", "connector_id: only push connectors accept documents through the API");
    }
}
