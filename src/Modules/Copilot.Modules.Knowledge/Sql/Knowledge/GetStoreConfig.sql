-- copilot:query GetStoreConfig :one
-- copilot:no-workspace a store by id with its sealed secret, for the registry; callers check the owner workspace
SELECT id, workspace_id, kind, endpoint, collection, secret, key_version, is_default, updated_at
FROM knowledge.stores WHERE id = @id AND deleted_at IS NULL;
