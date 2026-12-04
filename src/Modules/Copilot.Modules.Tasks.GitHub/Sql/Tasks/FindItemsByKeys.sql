-- copilot:query FindItemsByKeys :many
-- Read-only lookup of core tasks by key for the PR linker (Tasks.GitHub belongs to the tasks module, C-57 D3).
SELECT id, project_id, key FROM tasks.items WHERE workspace_id = @workspace_id AND key = ANY(@keys) AND deleted_at IS NULL;
