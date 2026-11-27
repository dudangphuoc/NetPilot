namespace Copilot.Modules.Runs.Persistence;

public sealed record ApprovalDecisionRow(ApprovalStatus Status, string? ArgsOverride);
