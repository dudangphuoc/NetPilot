using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tools.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Tools.Catalog;

/// <summary>Disconnect an MCP server; its tools disappear from the next run.</summary>
[RequiresPermission("tool.write")]
public sealed record RemoveMcpServerCommand(Guid WorkspaceId, Guid ServerId) : ICommand<bool>;

/// <summary>Handles <see cref="RemoveMcpServerCommand"/>.</summary>
public sealed class RemoveMcpServerCommandHandler(IWriteSession db, IClock clock) : ICommandHandler<RemoveMcpServerCommand, bool>
{
    public async ValueTask<bool> Handle(RemoveMcpServerCommand c, CancellationToken ct) =>
        await db.DeleteMcpServerAsync(c.WorkspaceId, c.ServerId, clock.UtcNow, ct) == 1 ? true : throw new NotFoundException("TOOL_MCP_NOT_FOUND", "No such MCP server");
}
