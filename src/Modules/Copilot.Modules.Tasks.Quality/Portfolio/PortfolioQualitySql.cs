using Copilot.Data;

namespace Copilot.Modules.Tasks.Quality.Portfolio;

public static partial class PortfolioQualitySql
{
    [SqlQuery("Tasks/PortfolioDoneFacts.sql")]
    public static partial Task<List<PortfolioDoneRow>> PortfolioDoneFactsAsync(this IReadSession db, Guid userId, Guid[] projectIds, DateTimeOffset from,
        DateTimeOffset to, CancellationToken ct);

    [SqlQuery("Tasks/PortfolioBlockerFacts.sql")]
    public static partial Task<List<PortfolioBlockerRow>> PortfolioBlockerFactsAsync(this IReadSession db, Guid userId, Guid[] projectIds, CancellationToken ct);

    [SqlQuery("Tasks/PortfolioGitHubPeople.sql")]
    public static partial Task<List<PortfolioGitHubPersonRow>> PortfolioGitHubPeopleAsync(this IReadSession db, Guid userId, Guid[] projectIds,
        CancellationToken ct);
}
