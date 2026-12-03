using Copilot.Cqrs;
using Copilot.Data;
using Copilot.Modules.Identity.Access;

namespace Copilot.Modules.Tasks.Portfolio;

[Access(AccessKind.Authenticated)]
public sealed record ListPortfolioProjectsQuery() : IQuery<List<PortfolioProjectRow>>;

public sealed class ListPortfolioProjectsQueryHandler(IReadSession db, ICurrentUser user) : IQueryHandler<ListPortfolioProjectsQuery, List<PortfolioProjectRow>>
{
    public async ValueTask<List<PortfolioProjectRow>> Handle(ListPortfolioProjectsQuery q, CancellationToken ct) =>
        await new PortfolioScope(db, user).ProjectsAsync([], ct);
}
