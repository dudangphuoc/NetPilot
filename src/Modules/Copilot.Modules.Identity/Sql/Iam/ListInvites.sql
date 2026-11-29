-- copilot:query ListInvites :many
SELECT code, workspace_id, role, created_by, created_at, expires_at, max_uses, uses, revoked_at
FROM iam.invites WHERE workspace_id = @workspace_id ORDER BY created_at DESC LIMIT 100;
