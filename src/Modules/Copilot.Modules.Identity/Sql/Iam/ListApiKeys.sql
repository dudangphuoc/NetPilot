-- copilot:query ListApiKeys :many
-- copilot:no-workspace a user lists their own keys across workspaces
SELECT id, name, hint, workspace_id, created_at, last_used_at, revoked_at FROM iam.api_keys WHERE user_id = @user_id ORDER BY created_at DESC;
