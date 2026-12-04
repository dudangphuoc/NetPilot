-- copilot:query DeleteItems :many
-- Soft delete of the live tasks of one project among @ids; updated_at and version move so project knowledge re-reads them.
UPDATE tasks.items SET deleted_at = @now, updated_at = @now, version = version + 1
WHERE workspace_id = @workspace_id AND project_id = @project_id AND id = ANY(@ids) AND deleted_at IS NULL
RETURNING id, key;
