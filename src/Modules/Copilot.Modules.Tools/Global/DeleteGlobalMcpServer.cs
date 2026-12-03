using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tools.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tools.Global;

[Access(AccessKind.Authenticated)]
public sealed record DeleteGlobalMcpServerCommand(Guid Id) : ICommand<bool>;

public sealed class DeleteGlobalMcpServerCommandHandler(IWriteSession db, IClock clock, GlobalMcpAccess access) : ICommandHandler<DeleteGlobalMcpServerCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteGlobalMcpServerCommand c, CancellationToken ct)
    {
        await access.RequireAdminAsync(ct);
        return await db.DeleteMcpServerAsync(await access.WorkspaceAsync(ct), c.Id, clock.UtcNow, ct) == 1 ? true
            : throw new NotFoundException("TOOL_MCP_NOT_FOUND", "No such MCP server");
    }
}
