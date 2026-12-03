using Copilot.Cqrs;

namespace Copilot.Modules.Tasks.Quality.Portfolio;

[Access(AccessKind.Authenticated)]
public sealed record GetPortfolioPerformanceQuery(PortfolioPerformanceFilter Filter) : IQuery<PortfolioPerformance>;

public sealed class GetPortfolioPerformanceQueryHandler(PortfolioPerformanceReader reader) : IQueryHandler<GetPortfolioPerformanceQuery, PortfolioPerformance>
{
    public async ValueTask<PortfolioPerformance> Handle(GetPortfolioPerformanceQuery q, CancellationToken ct) => await reader.ReadAsync(q.Filter, ct);
}
