-- copilot:query InterruptConnectorRuns :exec
-- Runs left 'running' by a worker that lost its lease (crash, restart) are closed before a new run starts.
UPDATE knowledge.connector_runs
SET status = 'failed', error = 'KNOWLEDGE_CONNECTOR_INTERRUPTED: the run stopped before it finished', finished_at = @now
WHERE workspace_id = @workspace_id AND connector_id = @connector_id AND status = 'running';
