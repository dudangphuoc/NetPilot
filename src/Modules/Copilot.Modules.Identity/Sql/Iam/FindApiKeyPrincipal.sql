-- copilot:query FindApiKeyPrincipal :one
-- copilot:no-workspace resolves a bearer token before any workspace is known
SELECT k.id AS key_id, k.user_id, k.workspace_id AS key_workspace_id, u.is_instance_admin
FROM iam.api_keys k JOIN iam.users u ON u.id = k.user_id
WHERE k.token_hash = @token_hash AND k.revoked_at IS NULL AND u.disabled_at IS NULL;
