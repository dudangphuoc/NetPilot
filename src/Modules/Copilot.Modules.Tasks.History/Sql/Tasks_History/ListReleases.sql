-- copilot:query ListReleases :many
-- Newest change first; @version narrows to the drafts and revisions of one version (its edit history).
SELECT id, project_id, version, revision, status, title, body, pr_refs::text AS pr_refs, item_refs::text AS item_refs, manual_notes, range_from, range_to,
       created_by, created_at, updated_at, published_by, published_at
FROM tasks_history.releases
WHERE workspace_id = @workspace_id
  AND (@project_id::uuid IS NULL OR project_id = @project_id)
  AND (@version::text IS NULL OR version = @version)
ORDER BY updated_at DESC, id DESC
LIMIT @limit;
