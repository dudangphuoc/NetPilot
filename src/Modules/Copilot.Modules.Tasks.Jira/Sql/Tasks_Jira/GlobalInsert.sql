-- copilot:query GlobalInsert :exec
-- copilot:no-workspace global connection of the instance.
INSERT INTO tasks_jira.global_connections (id, name, base_url, auth_email, secret, webhook_secret, webhook, poll_minutes, key_version, created_by, created_at,
                                           updated_at)
VALUES (@id, @name, @base_url, @auth_email, @secret, @webhook_secret, @webhook, @poll_minutes, @key_version, @created_by, @now, @now);
