-- copilot:query InsertApiKey :exec
INSERT INTO iam.api_keys (id, user_id, workspace_id, name, token_hash, hint, created_at)
VALUES (@id, @user_id, @workspace_id, @name, @token_hash, @hint, @now);
