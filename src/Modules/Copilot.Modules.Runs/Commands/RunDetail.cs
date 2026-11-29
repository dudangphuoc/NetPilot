using Copilot.Modules.Runs.Persistence;

namespace Copilot.Modules.Runs.Commands;

public sealed record RunDetail(RunRow Run, List<RunEventRow> Events, List<ApprovalRow> Approvals);
