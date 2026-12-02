using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

[RequiresPermission("workspace.read")]
public sealed record DeleteDocumentCommand(Guid WorkspaceId, Guid ConnectorId, string ExternalId) : ICommand<bool>;

public sealed class DeleteDocumentCommandHandler(IReadSession db, ICurrentUser user, WorkspaceAuthorizer auth, ConnectorDocuments documents)
    : ICommandHandler<DeleteDocumentCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteDocumentCommand c, CancellationToken ct)
    {
        var connector = await PushConnector.LoadAsync(db, user, auth, c.WorkspaceId, c.ConnectorId, ct);
        var existing = await documents.FindAsync(connector, c.ExternalId, ct);
        return existing is not null && await documents.DeleteAsync(c.WorkspaceId, connector.Id, connector.ContextPackId, existing, ct);
    }
}
