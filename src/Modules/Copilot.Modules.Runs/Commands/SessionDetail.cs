using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Commands;

/// <summary>A whole session: the thread's runs in order and its message tree (empty for a run outside
/// a thread).</summary>
public sealed record SessionDetail(Guid? ThreadId, List<RunRow> Runs, List<MessageRow> Messages);
