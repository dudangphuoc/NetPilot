-- copilot:query UpdateConnector :exec
-- A NULL @secret keeps the sealed secret, its key version and hint; @reset_cursor (config changed) makes the next run start over.
UPDATE knowledge.connectors
SET name = @name, config = @config::jsonb, cron = @cron, timezone = @timezone, enabled = @enabled, keep_deleted = @keep_deleted,
    max_documents = @max_documents, next_run_at = @next_run_at::timestamptz,
    secret = coalesce(@secret::bytea, secret), key_version = coalesce(@key_version::int, key_version),
    secret_hint = CASE WHEN @secret::bytea IS NULL THEN secret_hint ELSE @secret_hint END,
    cursor = CASE WHEN @reset_cursor THEN '' ELSE cursor END, updated_at = @now
WHERE workspace_id = @workspace_id AND id = @id AND deleted_at IS NULL;
