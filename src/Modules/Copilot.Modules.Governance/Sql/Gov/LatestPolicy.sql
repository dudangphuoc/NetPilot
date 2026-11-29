-- copilot:query LatestPolicy :one
SELECT version, yaml, created_at FROM gov.policies WHERE workspace_id = @workspace_id ORDER BY version DESC LIMIT 1;
