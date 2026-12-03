using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Policies;
using Copilot.Modules.Tasks.Reports.Rendering;

namespace Copilot.Modules.Tasks.Reports.Templates;

[RequiresPermission("tasks.read")]
public sealed record PreviewTaskTemplateSectionQuery(Guid WorkspaceId, Guid TemplateId, string? SectionKey, Guid[] ItemIds) : IQuery<string>;

public sealed class PreviewTaskTemplateSectionQueryHandler(IReadSession db, TaskPolicies policies, ReportComposer composer)
    : IQueryHandler<PreviewTaskTemplateSectionQuery, string>
{
    public async ValueTask<string> Handle(PreviewTaskTemplateSectionQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.Reports, ct);
        var source = await composer.LoadAsync(db, q.WorkspaceId, q.TemplateId, q.ItemIds, ct);
        if (string.IsNullOrWhiteSpace(q.SectionKey)) return composer.RenderDocument(source).Html;
        var section = source.Sections.FirstOrDefault(s => s.SectionKey == q.SectionKey.Trim())
            ?? throw new NotFoundException("TASKS_REPORTS_SECTION_NOT_FOUND", $"No section {q.SectionKey}");
        return composer.RenderSection(section, source.Data);
    }
}
