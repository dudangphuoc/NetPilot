-- copilot:query ListKnowledgePending :many
-- (project, UTC month) groups holding an entry whose current revision is not in Knowledge yet, oldest first (TASK-37).
SELECT e.workspace_id, e.project_id, date_trunc('month', e.at, 'UTC') AS month
FROM tasks_history.entries e
WHERE e.workspace_id = ANY(@workspace_ids::uuid[]) AND COALESCE(e.knowledge_revision, 0) <> e.revision
GROUP BY e.workspace_id, e.project_id, date_trunc('month', e.at, 'UTC')
ORDER BY min(e.at)
LIMIT @limit;
