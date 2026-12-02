using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

[Access(AccessKind.InstanceAdmin)]
public sealed record SetQuotaCommand(Guid? WorkspaceId, long MaxChunks, long MaxPackBytes, bool Clear) : ICommand<bool>;

public sealed class SetQuotaCommandHandler(IWriteSession db) : ICommandHandler<SetQuotaCommand, bool>
{
    public async ValueTask<bool> Handle(SetQuotaCommand c, CancellationToken ct)
    {
        if (c.MaxChunks < 0 || c.MaxPackBytes < 0) throw new InvalidArgumentException("VALIDATION_FAILED", "quota: 0 (unlimited) or more");
        var workspace = StoreAccess.Workspace(c.WorkspaceId);
        if (workspace is null)
        {
            if (c.Clear) throw new InvalidArgumentException("VALIDATION_FAILED", "clear: only a workspace quota can be cleared");
            await db.SetDefaultQuotaAsync(c.MaxChunks, c.MaxPackBytes, ct);
        }
        else if (c.Clear) await db.ClearWorkspaceQuotaAsync(workspace.Value, ct);
        else await db.UpsertWorkspaceQuotaAsync(workspace.Value, c.MaxChunks, c.MaxPackBytes, ct);
        return true;
    }
}
