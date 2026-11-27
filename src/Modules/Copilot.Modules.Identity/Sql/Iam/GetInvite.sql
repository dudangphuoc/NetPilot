-- copilot:query GetInvite :one
-- copilot:no-workspace a code is looked up before sign-in (the code is the secret); only a usable one comes back
SELECT i.code, i.workspace_id, w.name AS workspace_name, w.slug AS workspace_slug, i.role
FROM iam.invites i JOIN iam.workspaces w ON w.id = i.workspace_id AND w.deleted_at IS NULL
WHERE i.code = @code AND i.revoked_at IS NULL AND (i.expires_at IS NULL OR i.expires_at > @now)
  AND (i.max_uses IS NULL OR i.uses < i.max_uses);
