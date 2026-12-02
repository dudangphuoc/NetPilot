-- copilot:query HoldStoreLease :exec
-- Before each step of clearing the old store: the workspace still uses @store under this lease; refreshes the lease.
UPDATE knowledge.workspace_stores SET locked_at = @now
WHERE workspace_id = @workspace_id AND state = 'active' AND store_id = @store AND lease_id = @lease;
