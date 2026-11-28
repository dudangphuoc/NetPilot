-- copilot:query GetSource :one
SELECT id, thread_id, file_id, name, media_type, status, stage, error, chunks, entities, relations, created_by, created_at, updated_at, owner_user_id, instance_wide
FROM knowledge.sources WHERE workspace_id = @workspace_id AND id = @id AND deleted_at IS NULL;
