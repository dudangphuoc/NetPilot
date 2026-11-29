-- copilot:query InsertCompaction :exec
-- At most one open compaction per thread: a second request while one is pending or running inserts nothing (0 rows).
INSERT INTO runs.compactions (id, thread_id, upto_message_id, workspace_id, requested_by, trigger, instructions, created_at)
VALUES (@id, @thread_id, @upto_message_id, @workspace_id, @requested_by, @trigger, @instructions, @now)
ON CONFLICT (thread_id) WHERE status IN ('pending', 'running') DO NOTHING;
