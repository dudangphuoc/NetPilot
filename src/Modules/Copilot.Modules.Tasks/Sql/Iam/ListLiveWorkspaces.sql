-- copilot:query ListLiveWorkspaces :many
-- copilot:no-workspace background workers: every live workspace; a workspace needs no policy row to use tasks (D37).
SELECT id AS workspace_id FROM iam.workspaces WHERE deleted_at IS NULL ORDER BY id LIMIT 10000;
