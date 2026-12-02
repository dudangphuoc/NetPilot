-- copilot:query UpdateStore :exec
-- A NULL @secret keeps the sealed secret, its key version and hint.
UPDATE knowledge.stores
SET name = @name, endpoint = @endpoint, collection = @collection, is_default = @is_default,
    secret = coalesce(@secret::bytea, secret), key_version = coalesce(@key_version::int, key_version),
    secret_hint = CASE WHEN @secret::bytea IS NULL THEN secret_hint ELSE @secret_hint END, updated_at = @now
WHERE id = @id AND deleted_at IS NULL AND workspace_id IS NOT DISTINCT FROM @workspace_id::uuid;
