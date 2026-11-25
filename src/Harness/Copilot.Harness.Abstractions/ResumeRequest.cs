namespace Copilot.Harness;

/// <summary>Continues a suspended run with approval decisions and/or client tool results.</summary>
public sealed record ResumeRequest(string RunId, IReadOnlyList<ApprovalDecision> Approvals, IReadOnlyList<ClientToolResult> ClientResults);
