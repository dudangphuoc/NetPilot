-- copilot:query MaxTemplateVersion :scalar
SELECT coalesce(max(version), 0) FROM agents.templates WHERE workspace_id = @workspace_id AND key = @key;
