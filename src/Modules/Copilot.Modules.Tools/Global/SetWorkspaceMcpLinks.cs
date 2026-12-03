using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tools.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tools.Global;

[Access(AccessKind.Authenticated)]
public sealed record SetWorkspaceMcpLinksCommand(Guid WorkspaceId, Guid[] ServerIds) : ICommand<List<Guid>>;

public sealed class SetWorkspaceMcpLinksCommandHandler(IWriteSession db, IClock clock, ICurrentUser user, GlobalMcpAccess access)
    : ICommandHandler<SetWorkspaceMcpLinksCommand, List<Guid>>
{
    public async ValueTask<List<Guid>> Handle(SetWorkspaceMcpLinksCommand c, CancellationToken ct)
    {
        await access.RequireProjectAdminAsync(c.WorkspaceId, ct);
        if (c.ServerIds.Length > 100)
            throw new ValidationException(new Dictionary<string, string> { ["server_ids"] = "At most 100 servers" });
        await db.McpLinksReplaceAsync(c.WorkspaceId, [.. c.ServerIds.Distinct()], await access.WorkspaceAsync(ct), user.UserId, clock.UtcNow, ct);
        return [.. (await db.McpLinksListAsync(c.WorkspaceId, ct)).Select(l => l.McpServerId)];
    }
}
