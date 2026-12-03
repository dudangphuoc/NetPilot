using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Policies;
using Copilot.Modules.Tasks.Reports.Persistence;

namespace Copilot.Modules.Tasks.Reports.Templates;

[RequiresPermission("tasks.read")]
public sealed record ListTaskTemplateSectionsQuery(Guid WorkspaceId, Guid TemplateId) : IQuery<List<SectionRow>>;

public sealed class ListTaskTemplateSectionsQueryHandler(IReadSession db, TaskPolicies policies)
    : IQueryHandler<ListTaskTemplateSectionsQuery, List<SectionRow>>
{
    public async ValueTask<List<SectionRow>> Handle(ListTaskTemplateSectionsQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.Reports, ct);
        _ = await db.GetTemplateAsync(q.WorkspaceId, q.TemplateId, ct)
            ?? throw new NotFoundException("TASKS_REPORTS_TEMPLATE_NOT_FOUND", "No such report template");
        return await db.ListLatestSectionsAsync(q.WorkspaceId, q.TemplateId, ct);
    }
}
