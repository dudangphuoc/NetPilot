using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Knowledge.Connectors;
using Copilot.Modules.Knowledge.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Knowledge.Commands;

[RequiresPermission("workspace.read")]
public sealed record RunConnectorCommand(Guid WorkspaceId, Guid Id) : ICommand<bool>;

public sealed class RunConnectorCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, WorkspaceAuthorizer auth) : ICommandHandler<RunConnectorCommand, bool>
{
    public async ValueTask<bool> Handle(RunConnectorCommand c, CancellationToken ct)
    {
        var connector = await ConnectorAccess.LoadAsync(db, user, auth, c.WorkspaceId, c.Id, ct);
        if (connector.Kind == ConnectorKinds.Push)
            throw new InvalidArgumentException("VALIDATION_FAILED", "push connectors receive documents through UpsertDocument; there is nothing to run");
        if (await db.RequestConnectorRunAsync(c.WorkspaceId, connector.Id, clock.UtcNow, ct) == 0) throw ConnectorAccess.NotFound();
        return true;
    }
}
