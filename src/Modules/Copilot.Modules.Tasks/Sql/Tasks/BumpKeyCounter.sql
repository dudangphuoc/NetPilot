-- copilot:query BumpKeyCounter :exec
-- A key written from outside (Jira import, rename to the Jira key) moves the counter so Copilot never hands out that number again.
INSERT INTO tasks.key_counters (workspace_id, prefix, last_number) VALUES (@workspace_id, @prefix, @number)
ON CONFLICT (workspace_id, prefix) DO UPDATE SET last_number = GREATEST(tasks.key_counters.last_number, EXCLUDED.last_number);
