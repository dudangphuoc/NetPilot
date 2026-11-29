using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Threads;

public sealed record RunInsight(RunStatRow Stats, long ContextWindow, string Reasoning, List<ToolActivity> Tools, List<NodeActivity> Nodes);
