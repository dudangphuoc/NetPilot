using Copilot.Data;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Tasks.Portfolio;

public sealed class PortfolioScope(IReadSession db, ICurrentUser user)
{
    public async Task<List<PortfolioProjectRow>> ProjectsAsync(IReadOnlyCollection<Guid> requested, CancellationToken ct)
    {
        if (user.KeyWorkspaceId is not null) return [];
        var all = await db.PortfolioProjectsAsync(user.RequireUser(), ct);
        if (requested.Count == 0) return all;
        var wanted = requested.ToHashSet();
        return [.. all.Where(p => wanted.Contains(p.ProjectId))];
    }
}
