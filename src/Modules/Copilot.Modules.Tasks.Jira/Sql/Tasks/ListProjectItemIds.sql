-- copilot:query ListProjectItemIds :many
SELECT id FROM tasks.items WHERE workspace_id = @workspace_id AND project_id = @project_id AND deleted_at IS NULL;
