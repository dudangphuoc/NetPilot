-- copilot:query RotateConnectionKey :exec
-- copilot:no-workspace by id after ConnectionAccess checked the owner
UPDATE llm.connections SET secret = @secret, key_version = @key_version, key_hint = @key_hint, rotated_at = @now
WHERE id = @id AND deleted_at IS NULL;
