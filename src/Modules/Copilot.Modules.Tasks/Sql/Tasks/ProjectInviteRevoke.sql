-- copilot:query ProjectInviteRevoke :scalar
-- copilot:no-workspace revokes one open invite of a project; returns its email, null when there was nothing open.
UPDATE tasks.project_invites SET revoked_at = @now
WHERE id = @id AND project_id = @project_id AND accepted_at IS NULL AND revoked_at IS NULL
RETURNING email;
