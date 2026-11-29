using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Providers.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Providers.Connections;

[RequiresPermission("provider.write")]
public sealed record SetByokPolicyCommand(Guid WorkspaceId, bool AllowUserKeys, bool AllowInstanceFallback) : ICommand<bool>;

public sealed class SetByokPolicyCommandHandler(IWriteSession db, IClock clock) : ICommandHandler<SetByokPolicyCommand, bool>
{
    public async ValueTask<bool> Handle(SetByokPolicyCommand c, CancellationToken ct)
    {
        await db.UpsertPolicyAsync(c.WorkspaceId, c.AllowUserKeys, c.AllowInstanceFallback, clock.UtcNow, ct);
        return true;
    }
}
