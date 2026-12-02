-- copilot:query StaleSources :many
-- Sources of the workspace whose chunks must not stay in a move target: deleted or failed (written twice while moving).
SELECT id AS source_id, thread_id, owner_user_id, instance_wide
FROM knowledge.sources WHERE workspace_id = @workspace_id AND NOT instance_wide AND (deleted_at IS NOT NULL OR status = 'failed');
