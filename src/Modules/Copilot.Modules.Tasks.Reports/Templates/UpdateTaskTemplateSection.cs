using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Policies;
using Copilot.Modules.Tasks.Reports.Persistence;
using Copilot.Modules.Tasks.Reports.Rendering;
using Copilot.Security;

namespace Copilot.Modules.Tasks.Reports.Templates;

[RequiresPermission("tasks.write")]
public sealed record UpdateTaskTemplateSectionCommand(Guid WorkspaceId, Guid TemplateId, string SectionKey, string? Title, string Html, int? ExpectedVersion)
    : ICommand<SectionRow>;

public sealed class UpdateTaskTemplateSectionCommandHandler(IWriteSession db, ICurrentUser user, TaskPolicies policies, ReportComposer composer, IClock clock)
    : ICommandHandler<UpdateTaskTemplateSectionCommand, SectionRow>
{
    public async ValueTask<SectionRow> Handle(UpdateTaskTemplateSectionCommand c, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(c.WorkspaceId, TaskFeatures.Reports, ct);
        var userId = user.RequireUser();
        _ = await db.LockTemplateAsync(c.WorkspaceId, c.TemplateId, ct)
            ?? throw new NotFoundException("TASKS_REPORTS_TEMPLATE_NOT_FOUND", "No such report template");
        var current = await db.GetLatestSectionAsync(c.WorkspaceId, c.TemplateId, c.SectionKey, ct)
            ?? throw new NotFoundException("TASKS_REPORTS_SECTION_NOT_FOUND", $"No section {c.SectionKey}");
        if (c.ExpectedVersion is { } expected && expected != current.Version) throw new ConcurrencyConflictException();
        var html = TemplateRules.Html(c.Html, "html");
        composer.RequireValid(html, "html");
        var title = TemplateRules.Title(c.Title, current.Title);
        if (html == current.Html && title == current.Title) return current;
        var now = clock.UtcNow;
        await db.InsertSectionAsync(Ids.New(), c.WorkspaceId, c.TemplateId, current.SectionKey, current.Version + 1, current.Position, current.Kind, title, html,
            userId, now, ct);
        await db.TouchTemplateAsync(c.WorkspaceId, c.TemplateId, now, ct);
        return await db.GetLatestSectionAsync(c.WorkspaceId, c.TemplateId, c.SectionKey, ct)
            ?? throw new NotFoundException("TASKS_REPORTS_SECTION_NOT_FOUND", $"No section {c.SectionKey}");
    }
}
