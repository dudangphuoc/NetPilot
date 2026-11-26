-- copilot:query GetMessage :one
SELECT id, thread_id, parent_id, role, text, run_id, created_at FROM runs.messages WHERE id = @id;
