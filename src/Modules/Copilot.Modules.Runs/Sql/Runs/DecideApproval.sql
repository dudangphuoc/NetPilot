-- copilot:query DecideApproval :exec
-- copilot:no-workspace by id after RunAccess; only a pending approval can be decided (first decision wins)
UPDATE runs.approvals SET status = @status, decided_by = @decided_by, args_override = @args_override::jsonb, decided_at = @now
WHERE id = @id AND status = 'pending';
