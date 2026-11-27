using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Commands;

/// <summary>Usage rows and whether they cover the whole workspace (false: only the caller's).</summary>
public sealed record UsageView(List<UsageRow> Rows, bool WorkspaceWide);
