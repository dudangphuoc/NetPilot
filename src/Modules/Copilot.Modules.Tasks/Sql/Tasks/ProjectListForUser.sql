-- copilot:query ProjectListForUser :many
-- copilot:no-workspace projects are shared per user (U1): every live project @user_id is a member of.
SELECT p.id, p.workspace_id, p.key, p.name, p.short_description, p.readme, p.default_repo_owner, p.default_repo_name, p.template, p.created_by, p.closed_at,
       p.created_at, p.updated_at, m.role
FROM tasks.project_members m
JOIN tasks.projects p ON p.id = m.project_id
WHERE m.user_id = @user_id
ORDER BY p.closed_at IS NOT NULL, p.name, p.id
LIMIT 1000;
