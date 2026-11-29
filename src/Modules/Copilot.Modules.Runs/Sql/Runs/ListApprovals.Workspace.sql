-- copilot:query ListWorkspaceApprovals :many
-- A workspace's approvals, newest first; status optional (pending queue for Admin Dashboard S-04).
SELECT id, run_id, workspace_id, call_id, tool, args::text AS args, rule, status, decided_by, decided_at, created_at FROM runs.approvals
WHERE workspace_id = @workspace_id AND (@status::text IS NULL OR status = @status)
ORDER BY created_at DESC LIMIT @limit;
