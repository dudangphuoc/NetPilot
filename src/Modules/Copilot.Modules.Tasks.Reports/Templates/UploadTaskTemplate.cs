using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Files.Storage;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Policies;
using Copilot.Modules.Tasks.Reports.Persistence;
using Copilot.Modules.Tasks.Reports.Rendering;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.Templates;

[RequiresPermission("tasks.write")]
public sealed record UploadTaskTemplateCommand(Guid WorkspaceId, string? Name, Guid FileId) : ICommand<TemplateRow>;

public sealed class UploadTaskTemplateCommandHandler(IWriteSession db, ICurrentUser user, TaskPolicies policies, FileStore files, ReportSandbox sandbox,
    ReportComposer composer, IClock clock) : ICommandHandler<UploadTaskTemplateCommand, TemplateRow>
{
    public async ValueTask<TemplateRow> Handle(UploadTaskTemplateCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.Reports, ct);
        var userId = user.RequireUser();
        var file = await files.GetAsync(userId, c.FileId, ct);
        if (file.WorkspaceId is { } ws && ws != c.WorkspaceId) throw new NotFoundException("FILE_NOT_FOUND", $"No file {c.FileId}");
        if (!file.Name.EndsWith(".docx", StringComparison.OrdinalIgnoreCase)) throw TemplateRules.Invalid("file_id", "A .docx template is required");
        var name = TemplateRules.Name(c.Name, Path.GetFileNameWithoutExtension(file.Name));
        var sections = await sandbox.SplitAsync(file.Name, file.Content, ct);
        TemplateRules.Sections(sections);
        foreach (var s in sections) composer.RequireValid(s.Html, s.Key);
        var id = Ids.New();
        var now = clock.UtcNow;
        await db.InsertTemplateAsync(id, c.WorkspaceId, name, file.Id, "", userId, now, ct);
        await db.InsertSectionsAsync(c.WorkspaceId, id, [.. sections.Select(_ => Ids.New())], [.. sections.Select(s => s.Key)],
            [.. sections.Select((_, i) => i)], [.. sections.Select(s => s.Kind)], [.. sections.Select(s => s.Title)], [.. sections.Select(s => s.Html)], userId, now, ct);
        return await db.GetTemplateAsync(c.WorkspaceId, id, ct) ?? throw new NotFoundException("TASKS_REPORTS_TEMPLATE_NOT_FOUND", "No such report template");
    }
}
