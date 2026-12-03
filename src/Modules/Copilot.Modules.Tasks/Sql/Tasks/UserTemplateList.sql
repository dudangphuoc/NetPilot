-- copilot:query UserTemplateList :many
-- copilot:no-workspace templates of @owner_user_id whose source project the owner still belongs to; subqueries stay inside p.workspace_id.
SELECT t.id, t.name, p.name AS source_name, t.source_project_id, t.created_at,
       coalesce((SELECT array_agg(f.name ORDER BY f.position, f.created_at, f.id) FROM tasks.project_fields f
                 WHERE f.workspace_id = p.workspace_id AND f.project_id = p.id AND f.kind <> 'builtin'), '{}') AS fields,
       coalesce((SELECT array_agg(v.name ORDER BY v.position, v.created_at, v.id) FROM tasks.project_views v
                 WHERE v.workspace_id = p.workspace_id AND v.project_id = p.id), '{}') AS views,
       (SELECT count(*)::int FROM tasks.project_workflows w WHERE w.workspace_id = p.workspace_id AND w.project_id = p.id) AS workflow_count
FROM tasks.user_project_templates t
JOIN tasks.projects p ON p.id = t.source_project_id
JOIN tasks.project_members m ON m.project_id = p.id AND m.user_id = t.owner_user_id
WHERE t.owner_user_id = @owner_user_id
ORDER BY t.created_at DESC, t.id DESC
LIMIT 200;
