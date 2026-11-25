-- copilot:query UpsertPolicy :exec
INSERT INTO llm.byok_policy (workspace_id, allow_user_keys, allow_instance_fallback, updated_at)
VALUES (@workspace_id, @allow_user_keys, @allow_instance_fallback, @now)
ON CONFLICT (workspace_id) DO UPDATE SET allow_user_keys = excluded.allow_user_keys,
    allow_instance_fallback = excluded.allow_instance_fallback, updated_at = excluded.updated_at;
