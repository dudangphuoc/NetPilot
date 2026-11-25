-- copilot:query InsertDefinition :exec
INSERT INTO agents.definitions (id, workspace_id, key, version, state, name, description, spec, created_by, created_at, updated_at)
VALUES (@id, @workspace_id, @key, @version, 'draft', @name, @description, @spec::jsonb, @created_by, @now, @now);
