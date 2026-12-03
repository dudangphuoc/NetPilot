-- copilot:query ProjectKnowledgeReleases :many
-- Documents of published releases of one project after the (@since, @since_id) mark; published documents never change (W9).
SELECT d.id, r.id AS release_id, r.version, d.kind, d.body, r.published_at
FROM tasks_history.release_documents d
JOIN tasks_history.releases r ON r.workspace_id = d.workspace_id AND r.id = d.release_id
WHERE d.workspace_id = @workspace_id AND r.project_id = @project_id AND r.status = 'published'
  AND (r.published_at, d.id) > (@since::timestamptz, @since_id::uuid)
ORDER BY r.published_at, d.id
LIMIT @limit;
