-- copilot:query TemplateVersions :many
-- Every version of every template of a workspace (environment pins and their choices).
SELECT key, version, body, created_at FROM agents.templates WHERE workspace_id = @workspace_id ORDER BY key, version;
