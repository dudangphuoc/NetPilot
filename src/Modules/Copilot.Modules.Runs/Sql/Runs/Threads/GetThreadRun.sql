-- copilot:query GetThreadRun :one
SELECT thread_id, user_message_id FROM runs.thread_runs WHERE run_id = @run_id;
