-- copilot:query ListLiveItemIds :many
-- Tasks among @ids that are not deleted.
SELECT id FROM tasks.items WHERE workspace_id = @workspace_id AND id = ANY(@ids) AND deleted_at IS NULL;
