using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;

namespace Copilot.Modules.Identity.Workspaces;

/// <summary>Any signed-in user creates a workspace and becomes its owner.</summary>
[Access(AccessKind.Authenticated)]
public sealed record CreateWorkspaceCommand(string Slug, string Name) : ICommand<Guid>;

/// <summary>Handles <see cref="CreateWorkspaceCommand"/>.</summary>
public sealed class CreateWorkspaceCommandHandler(IWriteSession db, IClock clock, ICurrentUser user) : ICommandHandler<CreateWorkspaceCommand, Guid>
{
    public async ValueTask<Guid> Handle(CreateWorkspaceCommand c, CancellationToken ct)
    {
        IdentityRules.Require(("slug", IdentityRules.IsSlug(c.Slug) && !WorkspaceHosts.Reserved.Contains(c.Slug), "Invalid or reserved slug"), ("name", IdentityRules.IsName(c.Name), "1–80 characters"));
        if (user.KeyWorkspaceId is not null) throw new ForbiddenException("IAM_KEY_SCOPED", "A workspace API key cannot create workspaces");
        if (await db.WorkspaceSlugTakenAsync(c.Slug, ct)) throw new ConflictException("IAM_SLUG_TAKEN", "Slug already used");
        var id = Ids.New();
        var now = clock.UtcNow;
        await db.InsertWorkspaceAsync(id, c.Slug, c.Name.Trim(), now, ct);
        await db.UpsertMemberAsync(id, user.RequireUser(), Roles.Owner, now, ct);
        return id;
    }
}
