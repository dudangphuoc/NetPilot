using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Commands;

public sealed record SessionDetail(Guid? ThreadId, List<RunRow> Runs, List<MessageRow> Messages);
