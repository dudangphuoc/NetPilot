-- copilot:query InsertApproval :exec
INSERT INTO runs.approvals (id, run_id, workspace_id, call_id, tool, args, rule, status, created_at)
VALUES (@id, @run_id, @workspace_id, @call_id, @tool, @args::jsonb, @rule, 'pending', @now) ON CONFLICT DO NOTHING;
