using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;

namespace Copilot.Modules.Identity.Users;

[Access(AccessKind.InstanceAdmin)]
public sealed record SetIntegrationsAdminCommand(Guid UserId, bool Value) : ICommand<bool>;

public sealed class SetIntegrationsAdminCommandHandler(IWriteSession db) : ICommandHandler<SetIntegrationsAdminCommand, bool>
{
    public async ValueTask<bool> Handle(SetIntegrationsAdminCommand c, CancellationToken ct)
    {
        await UserAdmin.RequireAsync(db, c.UserId, ct);
        await db.SetIntegrationsAdminAsync(c.UserId, c.Value, ct);
        return true;
    }
}
