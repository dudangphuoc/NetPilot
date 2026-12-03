-- copilot:query ListReleases :many
-- Newest change first. A release with a null project_id covers the whole workspace (as in LastPublishedRelease).
-- Without @version: null @project_id lists every release of the workspace, a project lists that project's releases.
-- With @version (the edit history of one release): the project must match exactly, null meaning the workspace-wide release.
SELECT id, project_id, version, revision, status, title, body, pr_refs::text AS pr_refs, item_refs::text AS item_refs, manual_notes, range_from, range_to,
       created_by, created_at, updated_at, published_by, published_at
FROM tasks_history.releases
WHERE workspace_id = @workspace_id
  AND ((@project_id::uuid IS NULL AND @version::text IS NULL) OR project_id IS NOT DISTINCT FROM @project_id)
  AND (@version::text IS NULL OR version = @version)
ORDER BY updated_at DESC, id DESC
LIMIT @limit;
