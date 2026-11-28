using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Threads;

/// <summary>One turn of a thread: usage, the last call's context split, the context window of its model, and what it
/// did besides the answer (reasoning, tools, graph nodes — C-51).</summary>
public sealed record RunInsight(RunStatRow Stats, long ContextWindow, string Reasoning, List<ToolActivity> Tools, List<NodeActivity> Nodes);
