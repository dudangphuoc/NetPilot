-- copilot:query GetApprovalDecision :one
-- copilot:no-workspace by id; the MCP session waiting on it created it
SELECT status, args_override::text AS args_override FROM runs.approvals WHERE id = @id;
