namespace Copilot.Modules.Tasks.Quality.Portfolio;

public sealed record PortfolioPerformance(List<PortfolioPerformanceRow> Rows, List<PortfolioBlockers> Blockers, DateOnly From, DateOnly To, Guid? WorkspaceId);
