-- copilot:query ListRuns :many
-- A workspace's runs, or (no workspace) the caller's personal runs.
SELECT id, workspace_id, user_id, thread_id, agent, agent_version, status, input_tokens, output_tokens, created_at, updated_at FROM runs.runs
WHERE (workspace_id = @workspace_id OR (@workspace_id::uuid IS NULL AND workspace_id IS NULL AND user_id = @user_id))
  AND (@status::text IS NULL OR status = @status)
ORDER BY created_at DESC LIMIT @limit;
