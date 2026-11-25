-- copilot:query ListThreads :many
-- The caller's threads in a workspace (or personal ones without workspace); pinned first, title search optional.
SELECT id, workspace_id, user_id, agent, title, pinned, created_at, updated_at FROM runs.threads
WHERE user_id = @user_id AND deleted_at IS NULL
  AND (workspace_id = @workspace_id OR (@workspace_id::uuid IS NULL AND workspace_id IS NULL))
  AND (@query::text IS NULL OR title ILIKE '%' || @query || '%')
ORDER BY pinned DESC, updated_at DESC LIMIT @limit;
