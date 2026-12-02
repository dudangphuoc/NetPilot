-- copilot:query InsertConnector :exec
INSERT INTO knowledge.connectors (id, workspace_id, kind, scope, name, config, secret, key_version, secret_hint, cron, timezone, enabled, keep_deleted,
                                  max_documents, owner_user_id, created_by, next_run_at, created_at, updated_at, target, context_pack_id)
VALUES (@id, @workspace_id, @kind, @scope, @name, @config::jsonb, @secret::bytea, @key_version::int, @secret_hint, @cron, @timezone, @enabled, @keep_deleted,
        @max_documents, @owner_user_id::uuid, @created_by, @next_run_at::timestamptz, @now, @now, @target, @context_pack_id::uuid);
