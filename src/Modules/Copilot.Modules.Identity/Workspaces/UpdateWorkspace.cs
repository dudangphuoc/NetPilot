using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Workspaces;

/// <summary>Rename a workspace or change its slug (and so its sub-domain); "main" keeps its slug.</summary>
[RequiresPermission("workspace.manage")]
public sealed record UpdateWorkspaceCommand(Guid WorkspaceId, string Slug, string Name) : ICommand<bool>;

/// <summary>Handles <see cref="UpdateWorkspaceCommand"/>.</summary>
public sealed class UpdateWorkspaceCommandHandler(IWriteSession db) : ICommandHandler<UpdateWorkspaceCommand, bool>
{
    public async ValueTask<bool> Handle(UpdateWorkspaceCommand c, CancellationToken ct)
    {
        IdentityRules.Require(("slug", IdentityRules.IsSlug(c.Slug) && !WorkspaceHosts.Reserved.Contains(c.Slug), "Invalid or reserved slug"),
            ("name", IdentityRules.IsName(c.Name), "1–80 characters"));
        var current = (await db.ListWorkspacesAdminAsync(ct)).FirstOrDefault(w => w.Id == c.WorkspaceId)
            ?? throw new NotFoundException("IAM_WORKSPACE_NOT_FOUND", "No such workspace");
        if (current.Slug == WorkspaceHosts.Main && c.Slug != WorkspaceHosts.Main)
            throw new ForbiddenException("IAM_MAIN_WORKSPACE", "The main workspace keeps its slug");
        if (c.Slug != current.Slug && await db.WorkspaceSlugTakenAsync(c.Slug, ct)) throw new ConflictException("IAM_SLUG_TAKEN", "Slug already used");
        await db.UpdateWorkspaceAsync(c.WorkspaceId, c.Slug, c.Name.Trim(), ct);
        return true;
    }
}
