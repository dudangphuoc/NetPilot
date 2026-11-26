using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Threads;

/// <summary>Per-turn insights, compactions and context settings of a thread (Chatbox context view, C-32).</summary>
public sealed record ThreadInsights(List<RunInsight> Runs, List<CompactionRow> Compactions, int AutoCompactPercent, long DefaultContextWindow);
