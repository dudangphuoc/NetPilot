-- copilot:query GetThread :one
-- copilot:no-workspace thread id lookup; handlers allow only its user
SELECT t.id, t.workspace_id, t.user_id, t.agent, t.title, t.pinned, t.created_at, t.updated_at,
       EXISTS (SELECT 1 FROM runs.thread_runs tr JOIN runs.runs r ON r.id = tr.run_id WHERE tr.thread_id = t.id AND r.status = 'suspended') AS waiting
FROM runs.threads t WHERE t.id = @id AND t.deleted_at IS NULL;
