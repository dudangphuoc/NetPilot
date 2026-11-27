using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Workspaces;

/// <summary>Soft-delete a workspace (instance admins): it leaves every list, its data stays; "main" cannot
/// go.</summary>
[Access(AccessKind.InstanceAdmin)]
public sealed record DeleteWorkspaceCommand(Guid WorkspaceId) : ICommand<bool>;

/// <summary>Handles <see cref="DeleteWorkspaceCommand"/>.</summary>
public sealed class DeleteWorkspaceCommandHandler(IWriteSession db, IClock clock) : ICommandHandler<DeleteWorkspaceCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteWorkspaceCommand c, CancellationToken ct)
    {
        var w = (await db.ListWorkspacesAdminAsync(ct)).FirstOrDefault(x => x.Id == c.WorkspaceId)
            ?? throw new NotFoundException("IAM_WORKSPACE_NOT_FOUND", "No such workspace");
        if (w.Slug == WorkspaceHosts.Main) throw new ForbiddenException("IAM_MAIN_WORKSPACE", "The main workspace cannot be deleted");
        await db.DeleteWorkspaceAsync(c.WorkspaceId, clock.UtcNow, ct);
        return true;
    }
}
