-- copilot:query ListLiveWorkspaceIds :many
-- copilot:no-workspace pull by key routed through a global connection skips projects whose hidden workspace was deleted.
SELECT id FROM iam.workspaces WHERE id = ANY(@ids) AND deleted_at IS NULL;
