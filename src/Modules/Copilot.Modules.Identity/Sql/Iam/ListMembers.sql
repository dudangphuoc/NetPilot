-- copilot:query ListMembers :many
SELECT u.id AS user_id, u.email, u.name, m.role, m.created_at
FROM iam.members m JOIN iam.users u ON u.id = m.user_id
WHERE m.workspace_id = @workspace_id AND u.disabled_at IS NULL
ORDER BY u.email;
