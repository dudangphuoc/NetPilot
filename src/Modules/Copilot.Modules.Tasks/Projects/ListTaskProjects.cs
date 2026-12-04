using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;
using Copilot.Modules.Tasks.Persistence;

namespace Copilot.Modules.Tasks.Projects;

[Access(AccessKind.Authenticated)]
public sealed record ListTaskProjectsQuery : IQuery<List<ProjectListRow>>;

public sealed class ListTaskProjectsQueryHandler(IReadSession db, ICurrentUser user) : IQueryHandler<ListTaskProjectsQuery, List<ProjectListRow>>
{
    public async ValueTask<List<ProjectListRow>> Handle(ListTaskProjectsQuery q, CancellationToken ct)
    {
        var all = await db.ProjectListForUserAsync(user.RequireUser(), ct);
        List<ProjectListRow> projects = user.KeyWorkspaceId is { } key ? [.. all.Where(p => p.WorkspaceId == key)] : all;
        var names = await AccessUsers.NamesAsync(db, projects.SelectMany(p => p.MemberIds).Select(id => (Guid?)id), ct);
        return [.. projects.Select(p => p with { Members = [.. p.MemberIds.Select(id => new ProjectMemberBrief(id, names.TryGetValue(id, out var n) ? n.Name : ""))] })];
    }
}
