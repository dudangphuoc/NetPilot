-- copilot:query GlobalUpdate :scalar
-- copilot:no-workspace the caller passes the stored sealed values again when a secret is kept. A shorter poll pulls the next run of the
-- projects of this connection forward at once.
WITH sooner AS (
    UPDATE tasks_jira.connections SET next_run_at = @now::timestamptz + make_interval(mins => @poll_minutes)
    WHERE global_connection_id = @id AND enabled AND next_run_at > @now::timestamptz + make_interval(mins => @poll_minutes)
    RETURNING id)
UPDATE tasks_jira.global_connections
SET name = @name, base_url = @base_url, auth_email = @auth_email, secret = @secret, webhook_secret = @webhook_secret, webhook = @webhook,
    poll_minutes = @poll_minutes, key_version = @key_version, updated_at = @now
WHERE id = @id
RETURNING 1;
