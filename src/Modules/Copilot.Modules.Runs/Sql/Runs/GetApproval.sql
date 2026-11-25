-- copilot:query GetApproval :one
-- copilot:no-workspace approval id lookup; RunAccess checks gov.approve in its workspace or ownership
SELECT id, run_id, workspace_id, call_id, tool, args::text AS args, rule, status, decided_by, decided_at, created_at FROM runs.approvals WHERE id = @id;
