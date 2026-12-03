namespace Copilot.Modules.Tasks.Quality.Metrics;

public static class QualityMetrics
{
    public const string DoneCount = "done_count";
    public const string CycleTimeMedianHours = "cycle_time_median_hours";
    public const string OnTimeRate = "on_time_rate";
    public const string ReopenRate = "reopen_rate";
    public const string ChangesRequestedRoundsAvg = "changes_requested_rounds_avg";

    public static decimal Ratio(int part, int whole) => Math.Round((decimal)part / whole, 4, MidpointRounding.AwayFromZero);

    public static decimal Round(decimal value) => Math.Round(value, 4, MidpointRounding.AwayFromZero);
}
