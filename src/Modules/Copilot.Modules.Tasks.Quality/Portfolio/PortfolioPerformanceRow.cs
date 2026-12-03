namespace Copilot.Modules.Tasks.Quality.Portfolio;

public sealed record PortfolioPerformanceRow(string GroupKey, string GroupName, string PeriodKey, string PeriodStart, int Throughput,
    double CycleTimeMedianHours, double OnTimeRate, int OnTimeSample, int QaRework);
