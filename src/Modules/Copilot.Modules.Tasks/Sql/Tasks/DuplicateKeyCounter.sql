-- copilot:query DuplicateKeyCounter :exec
INSERT INTO tasks.key_counters (workspace_id, prefix, last_number) VALUES (@workspace_id, @prefix, @number)
ON CONFLICT (workspace_id, prefix) DO UPDATE SET last_number = GREATEST(tasks.key_counters.last_number, EXCLUDED.last_number);
