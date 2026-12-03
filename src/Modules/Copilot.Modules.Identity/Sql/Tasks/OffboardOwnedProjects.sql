-- copilot:query OffboardOwnedProjects :many
-- copilot:no-workspace instance admins only: projects @user_id owns; offboarding needs a new owner for each (plan 13 D18, D23). Read only, Identity never writes tasks.
SELECT p.id AS project_id, p.key
FROM tasks.projects p
JOIN tasks.project_members m ON m.project_id = p.id
WHERE m.user_id = @user_id AND m.role = 'owner'
ORDER BY p.key;
