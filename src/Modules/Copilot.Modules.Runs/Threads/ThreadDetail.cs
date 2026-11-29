using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Threads;

public sealed record ThreadDetail(ThreadRow Thread, List<MessageRow> Messages);
