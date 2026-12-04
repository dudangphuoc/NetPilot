using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;
using Copilot.Modules.Tasks.Templates;

namespace Copilot.Modules.Tasks.Projects;

[Access(AccessKind.Authenticated)]
public sealed record CreateTaskProjectCommand(string Key, string Name, string? ShortDescription, string? Template = null, Guid? UserTemplateId = null)
    : ICommand<ProjectDetailRow>;

public sealed class CreateTaskProjectCommandHandler(IWriteSession db, ICurrentUser user, ProjectTemplateApplier templates, DuplicateProjects duplicates)
    : ICommandHandler<CreateTaskProjectCommand, ProjectDetailRow>
{
    public async ValueTask<ProjectDetailRow> Handle(CreateTaskProjectCommand c, CancellationToken ct)
    {
        var (key, name, summary) = ProjectRules.Normalize(c.Key, c.Name, c.ShortDescription);
        var template = c.UserTemplateId is not null ? null : ProjectTemplates.Find((c.Template ?? ProjectTemplates.None).Trim().ToLowerInvariant())
            ?? throw new ValidationException(new Dictionary<string, string> { ["template"] = $"One of {string.Join(", ", ProjectTemplates.All.Select(t => t.Id))}" });
        if (user.KeyWorkspaceId is not null) throw new ForbiddenException("TASKS_KEY_SCOPED", "A workspace API key cannot create projects");
        var owner = user.RequireUser();
        var source = c.UserTemplateId is { } id ? await SourceAsync(id, owner, ct) : null;
        if (await db.TemplateKeyTakenAsync(key, ct)) throw new ValidationException(new Dictionary<string, string> { ["key"] = "Another project uses this key" });
        await db.BeginAsync(ct);
        try
        {
            var project = await duplicates.InsertAsync(key, name, summary, source?.Template ?? template!.Id, owner, ct);
            if (source is not null) await duplicates.CopyStructureAsync(source, project, owner, ct);
            else await templates.ApplyAsync(project, template!, ct);
            await db.CommitAsync(ct);
            return project;
        }
        catch
        {
            await db.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private async Task<ProjectDetailRow> SourceAsync(Guid templateId, Guid owner, CancellationToken ct)
    {
        var saved = await db.UserTemplateGetAsync(templateId, owner, ct) ?? throw new NotFoundException("TASKS_TEMPLATE_NOT_FOUND", "No such template");
        var source = await db.ProjectGetAsync(saved.SourceProjectId, owner, ct);
        return source is { Role: not null } ? source : throw new NotFoundException("TASKS_TEMPLATE_NOT_FOUND", "No such template");
    }
}
