namespace Copilot.Harness;

/// <summary>A human decision on a pending tool call; ArgsJsonOverride lets the approver edit the arguments.</summary>
public sealed record ApprovalDecision(string ApprovalId, bool Approved, string DecidedBy, string? ArgsJsonOverride = null);
