-- copilot:query MovableSources :many
-- Sources whose chunks move with the workspace: ready, live, not instance-wide; chunks = how many the copy must hold.
SELECT id AS source_id, thread_id, owner_user_id, instance_wide, chunks
FROM knowledge.sources WHERE workspace_id = @workspace_id AND deleted_at IS NULL AND status = 'ready' AND NOT instance_wide
ORDER BY created_at, id;
