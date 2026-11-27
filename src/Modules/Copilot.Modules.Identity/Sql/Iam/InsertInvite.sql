-- copilot:query InsertInvite :exec
INSERT INTO iam.invites (code, workspace_id, role, created_by, created_at, expires_at, max_uses)
VALUES (@code, @workspace_id, @role, @created_by, @now, @expires_at, @max_uses);
