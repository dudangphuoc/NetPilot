-- copilot:query RequestConnectorRun :exec
UPDATE knowledge.connectors SET run_requested_at = @now
WHERE workspace_id = @workspace_id AND id = @id AND deleted_at IS NULL AND kind <> 'push';
