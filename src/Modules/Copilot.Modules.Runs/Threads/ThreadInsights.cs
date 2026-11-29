using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Threads;

public sealed record ThreadInsights(List<RunInsight> Runs, List<CompactionRow> Compactions, int AutoCompactPercent, long DefaultContextWindow);
