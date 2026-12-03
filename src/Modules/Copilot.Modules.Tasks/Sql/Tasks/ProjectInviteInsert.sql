-- copilot:query ProjectInviteInsert :exec
-- copilot:no-workspace one invite to a project (plan 13 D8); only the SHA-256 of the token is kept.
INSERT INTO tasks.project_invites (id, project_id, name, email, role, token_hash, created_by, created_at, expires_at)
VALUES (@id, @project_id, @name, @email, @role, @token_hash, @created_by, @now, @expires_at);
