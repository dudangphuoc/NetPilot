-- copilot:query ListSwitchedOffWorkspaces :many
-- copilot:no-workspace background workers: workspaces where the core key or @feature is switched off (D37).
SELECT DISTINCT workspace_id FROM tasks.feature_policies WHERE NOT enabled AND feature IN ('tasks', @feature) LIMIT 10000;
