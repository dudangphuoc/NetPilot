-- copilot:query InsertConnectorRun :exec
INSERT INTO knowledge.connector_runs (id, connector_id, workspace_id, status, trigger, started_at)
VALUES (@id, @connector_id, @workspace_id, 'running', @trigger, @now);
