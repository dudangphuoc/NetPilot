-- copilot:query ListEmbedKeys :many
SELECT id, agent, name, hint, allowed_origins, rate_per_minute, created_at, revoked_at
FROM iam.embed_keys WHERE workspace_id = @workspace_id ORDER BY created_at DESC;
