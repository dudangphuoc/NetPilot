using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Threads;

/// <summary>A thread with every message of every branch; clients build the tree from ParentId.</summary>
public sealed record ThreadDetail(ThreadRow Thread, List<MessageRow> Messages);
