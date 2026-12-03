-- copilot:query NextItemNumber :scalar
INSERT INTO tasks.key_counters (workspace_id, prefix, last_number) VALUES (@workspace_id, @prefix, 1)
ON CONFLICT (workspace_id, prefix) DO UPDATE SET last_number = tasks.key_counters.last_number + 1
RETURNING last_number;
