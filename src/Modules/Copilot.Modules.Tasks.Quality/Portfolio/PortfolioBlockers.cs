namespace Copilot.Modules.Tasks.Quality.Portfolio;

public sealed record PortfolioBlockers(string GroupKey, string GroupName, int OpenBlocked, double MedianAgeDays);
