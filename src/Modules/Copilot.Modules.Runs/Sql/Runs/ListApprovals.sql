-- copilot:query ListApprovals :many
-- copilot:no-workspace approvals of one run the caller may already see
SELECT id, run_id, workspace_id, call_id, tool, args::text AS args, rule, status, decided_by, decided_at, created_at FROM runs.approvals
WHERE run_id = @run_id ORDER BY created_at;
