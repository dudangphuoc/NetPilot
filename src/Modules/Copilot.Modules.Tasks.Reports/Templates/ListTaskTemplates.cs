using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Tasks.Extensibility;
using Copilot.Modules.Tasks.Policies;
using Copilot.Modules.Tasks.Reports.Persistence;

namespace Copilot.Modules.Tasks.Reports.Templates;

[RequiresPermission("tasks.read")]
public sealed record ListTaskTemplatesQuery(Guid WorkspaceId) : IQuery<List<TemplateRow>>;

public sealed class ListTaskTemplatesQueryHandler(IReadSession db, TaskPolicies policies) : IQueryHandler<ListTaskTemplatesQuery, List<TemplateRow>>
{
    public async ValueTask<List<TemplateRow>> Handle(ListTaskTemplatesQuery q, CancellationToken ct)
    {
        await policies.RequireEnabledAsync(q.WorkspaceId, TaskFeatures.Reports, ct);
        return await db.ListTemplatesAsync(q.WorkspaceId, ct);
    }
}
