-- copilot:query ProjectListForUser :many
-- copilot:no-workspace projects are shared per user (U1): every live project @user_id is a member of; subqueries stay inside p.workspace_id.
-- Newest first (D44). health is the worst Health option on an open item: Late, At risk, Needs update, On track; '' without values.
SELECT p.id, p.workspace_id, p.key, p.name, p.short_description, p.readme, p.default_repo_owner, p.default_repo_name, p.template, p.created_by, p.closed_at,
       p.created_at, p.updated_at, m.role,
       (SELECT count(*)::int FROM tasks.items i
        WHERE i.workspace_id = p.workspace_id AND i.project_id = p.id AND i.status_category <> 'done' AND i.deleted_remote_at IS NULL) AS open_items,
       coalesce((SELECT o.name
                 FROM tasks.project_fields f
                 JOIN tasks.item_field_values v ON v.workspace_id = f.workspace_id AND v.field_id = f.id
                 JOIN tasks.field_options o ON o.workspace_id = v.workspace_id AND o.id = v.option_id
                 JOIN tasks.items i ON i.workspace_id = v.workspace_id AND i.id = v.item_id
                 WHERE f.workspace_id = p.workspace_id AND f.project_id = p.id AND lower(f.name) = 'health' AND f.kind = 'single_select'
                   AND i.status_category <> 'done' AND i.deleted_remote_at IS NULL
                 ORDER BY CASE o.name WHEN 'Late' THEN 0 WHEN 'At risk' THEN 1 WHEN 'Needs update' THEN 2 ELSE 3 END, o.name
                 LIMIT 1), '') AS health,
       p.published_at IS NOT NULL AS published
FROM tasks.project_members m
JOIN tasks.projects p ON p.id = m.project_id
WHERE m.user_id = @user_id
ORDER BY p.created_at DESC, p.id DESC
LIMIT 1000;
