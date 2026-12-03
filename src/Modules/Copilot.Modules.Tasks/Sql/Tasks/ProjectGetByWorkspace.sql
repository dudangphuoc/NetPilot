-- copilot:query ProjectGetByWorkspace :one
-- The project a hidden workspace belongs to, with the role of @user_id; none for a standard workspace.
SELECT p.id, p.workspace_id, p.key, p.name, p.short_description, p.readme, p.default_repo_owner, p.default_repo_name, p.template, p.created_by, p.closed_at,
       p.created_at, p.updated_at, m.role
FROM tasks.projects p
LEFT JOIN tasks.project_members m ON m.project_id = p.id AND m.user_id = @user_id
WHERE p.workspace_id = @workspace_id;
