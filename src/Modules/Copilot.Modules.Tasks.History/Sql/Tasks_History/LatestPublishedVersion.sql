-- copilot:query LatestPublishedVersion :one
-- Newest published revision of one version; a new revision reuses its range, including an empty start (first release of the project).
SELECT id, project_id, version, revision, status, title, body, pr_refs::text AS pr_refs, item_refs::text AS item_refs, manual_notes, range_from, range_to,
       created_by, created_at, updated_at, published_by, published_at
FROM tasks_history.releases
WHERE workspace_id = @workspace_id AND project_id IS NOT DISTINCT FROM @project_id AND version = @version AND status = 'published'
ORDER BY revision DESC
LIMIT 1;
