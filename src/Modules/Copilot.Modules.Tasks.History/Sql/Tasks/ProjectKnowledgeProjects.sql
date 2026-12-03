-- copilot:query ProjectKnowledgeProjects :many
-- Projects of the given hidden workspaces with the README text fed into Knowledge (D30).
SELECT p.workspace_id, p.id, p.key, p.name, p.short_description, p.readme, p.created_by, p.updated_at
FROM tasks.projects p
WHERE p.workspace_id = ANY(@workspace_ids::uuid[])
ORDER BY p.workspace_id;
