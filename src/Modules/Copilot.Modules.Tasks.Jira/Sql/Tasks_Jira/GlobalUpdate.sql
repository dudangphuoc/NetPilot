-- copilot:query GlobalUpdate :scalar
-- copilot:no-workspace the caller passes the stored sealed values again when a secret is kept.
UPDATE tasks_jira.global_connections
SET name = @name, base_url = @base_url, auth_email = @auth_email, secret = @secret, webhook_secret = @webhook_secret, key_version = @key_version,
    updated_at = @now
WHERE id = @id
RETURNING 1;
