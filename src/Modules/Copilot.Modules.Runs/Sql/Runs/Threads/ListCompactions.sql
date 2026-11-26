-- copilot:query ListCompactions :many
-- copilot:no-workspace by thread; callers check the thread is the user's own (ThreadAccess) or are the worker
SELECT id, upto_message_id, trigger, status, summary, messages, tokens_before, tokens_after, model, error, created_at, done_at
FROM runs.compactions WHERE thread_id = @thread_id ORDER BY created_at;
