-- copilot:query ReleaseStoreLease :exec
UPDATE knowledge.workspace_stores SET lease_id = NULL, locked_at = NULL WHERE workspace_id = @workspace_id AND lease_id = @lease;
