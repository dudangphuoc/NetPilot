namespace Copilot.Modules.Runs.Persistence;

/// <summary>A pending approval of an MCP session with the session's agent ("mcp:&lt;app&gt;").</summary>
public sealed record McpApprovalRow(string Id, string RunId, Guid? WorkspaceId, string CallId, string Tool, string Args, string Rule, ApprovalStatus Status,
    Guid? DecidedBy, DateTimeOffset? DecidedAt, DateTimeOffset CreatedAt, string Agent);
