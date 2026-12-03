using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Bot;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Templates;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Projects;

[Access(AccessKind.Authenticated)]
public sealed record CreateTaskProjectCommand(string Key, string Name, string? ShortDescription, string? Template = null) : ICommand<ProjectDetailRow>;

public sealed class CreateTaskProjectCommandHandler(IWriteSession db, ICurrentUser user, IClock clock, ProjectMembers members, ProjectTemplateApplier templates,
    BotPerson bot)
    : ICommandHandler<CreateTaskProjectCommand, ProjectDetailRow>
{
    public async ValueTask<ProjectDetailRow> Handle(CreateTaskProjectCommand c, CancellationToken ct)
    {
        var (key, name, summary) = ProjectRules.Normalize(c.Key, c.Name, c.ShortDescription);
        var template = ProjectTemplates.Find((c.Template ?? ProjectTemplates.None).Trim().ToLowerInvariant())
            ?? throw new ValidationException(new Dictionary<string, string> { ["template"] = $"One of {string.Join(", ", ProjectTemplates.All.Select(t => t.Id))}" });
        if (user.KeyWorkspaceId is not null) throw new ForbiddenException("TASKS_KEY_SCOPED", "A workspace API key cannot create projects");
        var owner = user.RequireUser();
        if (await db.TemplateKeyTakenAsync(key, ct)) throw new ValidationException(new Dictionary<string, string> { ["key"] = "Another project uses this key" });
        await db.BeginAsync(ct);
        try
        {
            var project = await InsertAsync(key, name, summary, template.Id, owner, ct);
            await templates.ApplyAsync(project, template, ct);
            await db.CommitAsync(ct);
            return project;
        }
        catch
        {
            await db.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private async Task<ProjectDetailRow> InsertAsync(string key, string name, string summary, string template, Guid owner, CancellationToken ct)
    {
        var (workspaceId, projectId, now) = (Ids.New(), Ids.New(), clock.UtcNow);
        await db.ProjectInsertWorkspaceAsync(workspaceId, $"p-{workspaceId:N}", name, now, ct);
        await db.ProjectInsertAsync(projectId, workspaceId, key, name, summary, template, owner, now, ct);
        await db.ProjectUpsertMemberAsync(projectId, owner, ProjectRoles.Owner, owner, now, ct);
        await members.SyncAsync(workspaceId, owner, ProjectRole.Owner, ct);
        await bot.EnsureAsync(workspaceId, projectId, ct);
        return await db.ProjectGetAsync(projectId, owner, ct) ?? throw ProjectAccess.NotFound();
    }
}
