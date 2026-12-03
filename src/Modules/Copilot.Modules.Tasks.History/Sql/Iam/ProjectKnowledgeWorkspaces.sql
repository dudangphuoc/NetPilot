-- copilot:query ProjectKnowledgeWorkspaces :many
-- copilot:no-workspace background worker: live hidden workspaces of task projects (D3); their project knowledge is fed into Knowledge (D30).
SELECT id AS workspace_id FROM iam.workspaces WHERE kind = 'project' AND deleted_at IS NULL ORDER BY id LIMIT 10000;
