-- copilot:query GetThread :one
-- copilot:no-workspace thread id lookup; handlers allow only its user
SELECT id, workspace_id, user_id, agent, title, pinned, created_at, updated_at FROM runs.threads WHERE id = @id AND deleted_at IS NULL;
