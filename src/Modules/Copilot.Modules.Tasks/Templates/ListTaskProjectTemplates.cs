using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Tasks.Templates;

[Access(AccessKind.Authenticated)]
public sealed record ListTaskProjectTemplatesQuery : IQuery<List<ProjectTemplate>>;

public sealed class ListTaskProjectTemplatesQueryHandler(IReadSession db, ICurrentUser user) : IQueryHandler<ListTaskProjectTemplatesQuery, List<ProjectTemplate>>
{
    public async ValueTask<List<ProjectTemplate>> Handle(ListTaskProjectTemplatesQuery q, CancellationToken ct)
    {
        if (user.UserId is not { } me || user.KeyWorkspaceId is not null) return [.. ProjectTemplates.All];
        var mine = await db.UserTemplateListAsync(me, ct);
        return [.. ProjectTemplates.All, .. mine.Select(t => t.Template)];
    }
}
