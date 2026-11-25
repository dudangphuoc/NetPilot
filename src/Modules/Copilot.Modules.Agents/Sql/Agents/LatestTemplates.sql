-- copilot:query LatestTemplates :many
SELECT DISTINCT ON (key) key, version, body, created_at FROM agents.templates
WHERE workspace_id = @workspace_id ORDER BY key, version DESC;
