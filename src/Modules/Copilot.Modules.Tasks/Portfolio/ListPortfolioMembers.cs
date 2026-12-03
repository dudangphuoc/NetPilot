using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;
using Copilot.Modules.Tasks.Access;

namespace Copilot.Modules.Tasks.Portfolio;

[Access(AccessKind.Authenticated)]
public sealed record ListPortfolioMembersQuery(bool IncludeClosed) : IQuery<List<PortfolioMember>>;

public sealed class ListPortfolioMembersQueryHandler(IReadSession db, ICurrentUser user) : IQueryHandler<ListPortfolioMembersQuery, List<PortfolioMember>>
{
    public async ValueTask<List<PortfolioMember>> Handle(ListPortfolioMembersQuery q, CancellationToken ct)
    {
        var projects = (await new PortfolioScope(db, user).ProjectsAsync([], ct))
            .Where(p => ProjectRoles.Parse(p.Role) >= ProjectRole.Admin && (q.IncludeClosed || p.ClosedAt is null))
            .Select(p => p.ProjectId).ToArray();
        if (projects.Length == 0) return [];
        var rows = await db.PortfolioMembersAsync(user.RequireUser(), projects, ct);
        var users = (await db.PortfolioUsersAsync([.. rows.Select(r => r.UserId).Distinct()], ct)).ToDictionary(u => u.Id);
        return [.. rows.Select(r => users.TryGetValue(r.UserId, out var u)
            ? new PortfolioMember(r.UserId, u.Name, u.Email, u.Status, r.ProjectId, r.ProjectKey, r.ProjectName, r.Role, r.AddedAt)
            : new PortfolioMember(r.UserId, "", "", "", r.ProjectId, r.ProjectKey, r.ProjectName, r.Role, r.AddedAt))];
    }
}
