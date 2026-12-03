-- copilot:query ListMemberships :many
-- copilot:no-workspace lists every workspace of one user
SELECT w.id AS workspace_id, w.slug, w.name, m.role
FROM iam.members m JOIN iam.workspaces w ON w.id = m.workspace_id
WHERE m.user_id = @user_id AND w.deleted_at IS NULL AND w.kind = 'standard'
ORDER BY w.slug;
