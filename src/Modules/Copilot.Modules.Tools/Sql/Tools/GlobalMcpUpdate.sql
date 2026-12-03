-- copilot:query GlobalMcpUpdate :scalar
-- A null @auth_secret keeps the stored Authorization value.
UPDATE tools.mcp_servers
SET name = @name, url = @url, auth_secret = coalesce(@auth_secret, auth_secret), key_version = coalesce(@key_version, key_version),
    auth_hint = coalesce(@auth_hint, auth_hint), updated_at = @now
WHERE workspace_id = @workspace_id AND id = @id AND deleted_at IS NULL
RETURNING 1;
