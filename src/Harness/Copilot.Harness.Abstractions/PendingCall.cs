namespace Copilot.Harness;

public sealed record PendingCall(string CallId, string Tool, string ArgsJson, string Kind, string? ApprovalId, string Rule);
