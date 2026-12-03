-- copilot:query ListHistoryWorkspaces :many
-- copilot:no-workspace background worker: workspaces where both the tasks and tasks-history policies are on (TASK-37).
SELECT p.workspace_id
FROM tasks.feature_policies p
WHERE p.feature = 'tasks-history' AND p.enabled
  AND EXISTS (SELECT 1 FROM tasks.feature_policies c WHERE c.workspace_id = p.workspace_id AND c.feature = 'tasks' AND c.enabled)
ORDER BY p.workspace_id
LIMIT 10000;
