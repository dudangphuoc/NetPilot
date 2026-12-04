-- Projects deleted before deletion cleared publishing stay off the public directory.
UPDATE tasks.projects p SET published_at = NULL, public_slug = NULL
FROM iam.workspaces w
WHERE w.id = p.workspace_id AND w.deleted_at IS NOT NULL AND p.published_at IS NOT NULL;
