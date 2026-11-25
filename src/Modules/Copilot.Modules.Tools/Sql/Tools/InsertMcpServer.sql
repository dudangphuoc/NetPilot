-- copilot:query InsertMcpServer :exec
INSERT INTO tools.mcp_servers (id, workspace_id, name, url, auth_secret, key_version, auth_hint, created_by, created_at, updated_at)
VALUES (@id, @workspace_id, @name, @url, @auth_secret, @key_version, @auth_hint, @created_by, @now, @now);
