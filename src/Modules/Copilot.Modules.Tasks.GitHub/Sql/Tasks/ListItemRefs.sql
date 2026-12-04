-- copilot:query ListItemRefs :many
SELECT id, project_id, key FROM tasks.items WHERE workspace_id = @workspace_id AND id = ANY(@ids) AND deleted_at IS NULL;
