-- copilot:query ListWorkspacesAdmin :many
-- copilot:no-workspace instance admins only: every live workspace with its size and owners
SELECT w.id, w.slug, w.name, w.created_at,
       (SELECT count(*)::int FROM iam.members m WHERE m.workspace_id = w.id) AS members,
       coalesce((SELECT string_agg(u.email, ', ' ORDER BY u.email) FROM iam.members m JOIN iam.users u ON u.id = m.user_id
                 WHERE m.workspace_id = w.id AND m.role = 'owner'), '') AS owners
FROM iam.workspaces w
WHERE w.deleted_at IS NULL AND w.kind = 'standard'
ORDER BY (w.slug = 'main') DESC, w.created_at;
