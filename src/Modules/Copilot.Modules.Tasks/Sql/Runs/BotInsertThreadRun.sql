-- copilot:query BotInsertThreadRun :exec
INSERT INTO runs.thread_runs (run_id, thread_id, user_message_id, created_at) VALUES (@run_id, @thread_id, @user_message_id, @now);
