namespace Copilot.Modules.Tasks.Quality.Portfolio;

public sealed record PortfolioPerformanceFilter(string Group, string Period, DateOnly? From, DateOnly? To, IReadOnlyList<Guid> ProjectIds);
