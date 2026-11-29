using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Commands;

public sealed record UsageView(List<UsageRow> Rows, bool WorkspaceWide);
