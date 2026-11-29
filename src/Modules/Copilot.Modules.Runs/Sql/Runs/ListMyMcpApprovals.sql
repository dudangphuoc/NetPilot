-- copilot:query ListMyMcpApprovals :many
-- copilot:no-workspace the caller's own pending approvals of MCP sessions (Chatbox shows them, C-37)
SELECT a.id, a.run_id, a.workspace_id, a.call_id, a.tool, a.args::text AS args, a.rule, a.status, a.decided_by, a.decided_at, a.created_at, r.agent
FROM runs.approvals a JOIN runs.runs r ON r.id = a.run_id
WHERE r.user_id = @user_id AND r.agent LIKE 'mcp:%' AND a.status = 'pending'
ORDER BY a.created_at;
