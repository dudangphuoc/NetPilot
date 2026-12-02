-- copilot:query LatestConnectorRuns :many
-- The newest run of each listed connector (one index scan per connector on connector_runs_connector).
SELECT DISTINCT ON (connector_id) id, connector_id, status, trigger, cursor, added, updated, deleted, skipped, failed, error, started_at, finished_at
FROM knowledge.connector_runs
WHERE workspace_id = @workspace_id AND connector_id = ANY(@connector_ids)
ORDER BY connector_id, started_at DESC;
