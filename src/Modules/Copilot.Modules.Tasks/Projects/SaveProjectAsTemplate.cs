using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Templates;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Projects;

[Access(AccessKind.Authenticated)]
public sealed record SaveProjectAsTemplateCommand(Guid ProjectId, string Name) : ICommand<ProjectTemplate>;

public sealed class SaveProjectAsTemplateCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectAccess access)
    : ICommandHandler<SaveProjectAsTemplateCommand, ProjectTemplate>
{
    public async ValueTask<ProjectTemplate> Handle(SaveProjectAsTemplateCommand c, CancellationToken ct)
    {
        if (user.KeyWorkspaceId is not null) throw new ForbiddenException("TASKS_KEY_SCOPED", "A workspace API key cannot save templates");
        var project = await access.RequireAsync(c.ProjectId, ProjectRole.Admin, ct);
        var name = (c.Name ?? "").Trim();
        if (name.Length is < 1 or > 80) throw new ValidationException(new Dictionary<string, string> { ["name"] = "1–80 characters" });
        var (id, owner) = (Ids.New(), user.RequireUser());
        await db.UserTemplateInsertAsync(id, owner, name, project.Id, clock.UtcNow, ct);
        return (await db.UserTemplateListAsync(owner, ct)).First(t => t.Id == id).Template;
    }
}
