-- copilot:query ListFeedback :many
-- A workspace's votes, newest first, with the answer, its question and the thread's agent; rating optional.
SELECT f.message_id, a.thread_id, f.rating, f.reason, coalesce(q.text, '') AS question, a.text AS answer, t.agent, f.user_id, f.updated_at
FROM runs.feedback f
JOIN runs.messages a ON a.id = f.message_id
JOIN runs.threads t ON t.id = a.thread_id
LEFT JOIN runs.messages q ON q.id = a.parent_id
WHERE f.workspace_id = @workspace_id AND (@rating::smallint IS NULL OR f.rating = @rating)
ORDER BY f.updated_at DESC LIMIT @limit;
