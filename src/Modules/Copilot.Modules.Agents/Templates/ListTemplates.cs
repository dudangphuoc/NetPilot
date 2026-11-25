using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Agents.Persistence;

namespace Copilot.Modules.Agents.Templates;

/// <summary>Latest version of each prompt template in a workspace.</summary>
[RequiresPermission("workspace.read")]
public sealed record ListTemplatesQuery(Guid WorkspaceId) : IQuery<List<TemplateRow>>;

/// <summary>Handles <see cref="ListTemplatesQuery"/>.</summary>
public sealed class ListTemplatesQueryHandler(IReadSession db) : IQueryHandler<ListTemplatesQuery, List<TemplateRow>>
{
    public async ValueTask<List<TemplateRow>> Handle(ListTemplatesQuery q, CancellationToken ct) => await db.LatestTemplatesAsync(q.WorkspaceId, ct);
}
