namespace Copilot.Harness;

public sealed record ApprovalDecision(string ApprovalId, bool Approved, string DecidedBy, string? ArgsJsonOverride = null);
