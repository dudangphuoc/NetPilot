-- copilot:query InsertEmbedKey :exec
INSERT INTO iam.embed_keys (id, workspace_id, agent, name, token_hash, hint, allowed_origins, rate_per_minute, created_by, created_at)
VALUES (@id, @workspace_id, @agent, @name, @token_hash, @hint, @allowed_origins, @rate_per_minute, @created_by, @now);
