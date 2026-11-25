-- copilot:query ListMessages :many
SELECT id, thread_id, parent_id, role, text, run_id, created_at FROM runs.messages WHERE thread_id = @thread_id ORDER BY created_at, id;
