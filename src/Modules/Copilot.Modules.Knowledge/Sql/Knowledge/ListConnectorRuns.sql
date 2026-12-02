-- copilot:query ListConnectorRuns :many
SELECT id, connector_id, status, trigger, cursor, added, updated, deleted, skipped, failed, error, started_at, finished_at
FROM knowledge.connector_runs
WHERE workspace_id = @workspace_id AND connector_id = @connector_id
ORDER BY started_at DESC, id DESC
LIMIT @limit;
