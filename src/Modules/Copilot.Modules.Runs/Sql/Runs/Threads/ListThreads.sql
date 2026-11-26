-- copilot:query ListThreads :many
-- The caller's threads in a workspace (or personal ones without workspace); pinned first, title search optional;
-- waiting = a run of the thread is suspended (approval or client tool) — the Chatbox shows a dot.
SELECT t.id, t.workspace_id, t.user_id, t.agent, t.title, t.pinned, t.created_at, t.updated_at,
       EXISTS (SELECT 1 FROM runs.thread_runs tr JOIN runs.runs r ON r.id = tr.run_id WHERE tr.thread_id = t.id AND r.status = 'suspended') AS waiting
FROM runs.threads t
WHERE t.user_id = @user_id AND t.deleted_at IS NULL
  AND (t.workspace_id = @workspace_id OR (@workspace_id::uuid IS NULL AND t.workspace_id IS NULL))
  AND (@query::text IS NULL OR t.title ILIKE '%' || @query || '%')
ORDER BY t.pinned DESC, t.updated_at DESC LIMIT @limit;
