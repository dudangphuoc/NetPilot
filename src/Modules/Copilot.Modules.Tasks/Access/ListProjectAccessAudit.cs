using Copilot.Cqrs;
using Copilot.Data;

namespace Copilot.Modules.Tasks.Access;

[Access(AccessKind.Authenticated)]
public sealed record ListProjectAccessAuditQuery(Guid ProjectId, int Limit) : IQuery<List<ProjectAuditEntry>>;

public sealed class ListProjectAccessAuditQueryHandler(IReadSession db, ProjectAccess access) : IQueryHandler<ListProjectAccessAuditQuery, List<ProjectAuditEntry>>
{
    public async ValueTask<List<ProjectAuditEntry>> Handle(ListProjectAccessAuditQuery q, CancellationToken ct)
    {
        var project = await access.RequireAsync(q.ProjectId, ProjectRole.Admin, ct);
        var rows = await db.ProjectAuditListAsync(project.Id, q.Limit is >= 1 and <= 500 ? q.Limit : 100, ct);
        var names = await AccessUsers.NamesAsync(db, rows.SelectMany(r => new[] { r.ActorId, r.TargetUserId }), ct);
        return [.. rows.Select(r => new ProjectAuditEntry(r, Name(names, r.ActorId), Name(names, r.TargetUserId)))];
    }

    private static string Name(Dictionary<Guid, ProjectUserNames> names, Guid? id) => id is { } v && names.TryGetValue(v, out var n) ? n.Name : "";
}
