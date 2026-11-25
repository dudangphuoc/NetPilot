-- copilot:query MaxVersion :scalar
SELECT coalesce(max(version), 0) FROM agents.definitions WHERE workspace_id = @workspace_id AND key = @key;
