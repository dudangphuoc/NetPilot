-- copilot:query ExpireApproval :exec
-- copilot:no-workspace by id; an MCP approval nobody decided in time reads as rejected by no one
UPDATE runs.approvals SET status = 'rejected', decided_at = @now WHERE id = @id AND status = 'pending';
