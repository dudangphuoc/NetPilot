using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Templates;

namespace Copilot.Modules.Tasks.Projects;

[Access(AccessKind.Authenticated)]
public sealed record DuplicateTaskProjectCommand(Guid ProjectId, string Key, string Name, bool CopyMembers, bool CopyOpenItems, bool CopyConnections)
    : ICommand<ProjectDetailRow>;

public sealed class DuplicateTaskProjectCommandHandler(IWriteSession db, ICurrentUser user, ProjectAccess access, DuplicateProjects duplicates)
    : ICommandHandler<DuplicateTaskProjectCommand, ProjectDetailRow>
{
    public async ValueTask<ProjectDetailRow> Handle(DuplicateTaskProjectCommand c, CancellationToken ct)
    {
        if (user.KeyWorkspaceId is not null) throw new ForbiddenException("TASKS_KEY_SCOPED", "A workspace API key cannot create projects");
        var source = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var owner = user.RequireUser();
        var (key, name, summary) = ProjectRules.Normalize(c.Key, c.Name, source.ShortDescription);
        if (await db.TemplateKeyTakenAsync(key, ct)) throw new ValidationException(new Dictionary<string, string> { ["key"] = "Another project uses this key" });
        await db.BeginAsync(ct);
        try
        {
            var target = await duplicates.InsertAsync(key, name, summary, source.Template, owner, ct);
            await duplicates.CopyStructureAsync(source, target, owner, ct);
            if (c.CopyOpenItems) await duplicates.CopyOpenItemsAsync(source, target, ct);
            if (c.CopyMembers) await duplicates.InviteMembersAsync(source, target, owner, ct);
            if (c.CopyConnections) await duplicates.CopyConnectionsAsync(source, target, ct);
            await db.CommitAsync(ct);
            return target;
        }
        catch
        {
            await db.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
