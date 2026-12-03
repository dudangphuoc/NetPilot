-- copilot:query BotInsertMessage :exec
INSERT INTO runs.messages (id, thread_id, parent_id, role, text, run_id, created_at) VALUES (@id, @thread_id, @parent_id, @role, @text, @run_id, @now);
