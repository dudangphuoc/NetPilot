-- copilot:query GetConnection :one
-- copilot:no-workspace looked up by id; the handler checks the owner (ConnectionAccess)
SELECT id, owner_kind, workspace_id, user_id, name, protocol, provider_type, endpoint, key_hint, default_model, created_at, rotated_at
FROM llm.connections WHERE id = @id AND deleted_at IS NULL;
