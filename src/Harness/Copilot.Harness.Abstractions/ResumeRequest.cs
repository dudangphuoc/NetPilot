namespace Copilot.Harness;

public sealed record ResumeRequest(string RunId, IReadOnlyList<ApprovalDecision> Approvals, IReadOnlyList<ClientToolResult> ClientResults);
