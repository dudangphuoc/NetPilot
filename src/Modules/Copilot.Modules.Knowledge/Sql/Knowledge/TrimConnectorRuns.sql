-- copilot:query TrimConnectorRuns :exec
-- Keeps the 50 newest runs of a connector.
DELETE FROM knowledge.connector_runs
WHERE workspace_id = @workspace_id AND connector_id = @connector_id
  AND id NOT IN (SELECT id FROM knowledge.connector_runs WHERE workspace_id = @workspace_id AND connector_id = @connector_id
                 ORDER BY started_at DESC, id DESC LIMIT 50);
