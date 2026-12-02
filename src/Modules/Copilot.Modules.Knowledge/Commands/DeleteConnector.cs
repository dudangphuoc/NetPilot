using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Context;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Knowledge.Commands;

[RequiresPermission("workspace.read")]
public sealed record DeleteConnectorCommand(Guid WorkspaceId, Guid Id, bool KeepSources) : ICommand<bool>;

public sealed class DeleteConnectorCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, WorkspaceAuthorizer auth, IContextWriter contexts)
    : ICommandHandler<DeleteConnectorCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteConnectorCommand c, CancellationToken ct)
    {
        var connector = await ConnectorAccess.LoadAsync(db, user, auth, c.WorkspaceId, c.Id, ct);
        if (await db.DeleteConnectorAsync(c.WorkspaceId, connector.Id, !c.KeepSources, clock.UtcNow, ct) == 0) throw ConnectorAccess.NotFound();
        if (!c.KeepSources) return true;
        if (connector.ContextPackId is { } pack) await contexts.DetachAsync(pack, connector.Id, ct);
        else await db.DetachConnectorSourcesAsync(c.WorkspaceId, connector.Id, ct);
        return true;
    }
}
