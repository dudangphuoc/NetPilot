namespace Copilot.Harness;

/// <summary>A tool call the run is waiting on: Kind is approval or client.</summary>
public sealed record PendingCall(string CallId, string Tool, string ArgsJson, string Kind, string? ApprovalId, string Rule);
