-- copilot:query GetEnvironment :one
SELECT name, settings::text AS settings, updated_by, updated_at, promoted_at FROM agents.environments WHERE workspace_id = @workspace_id AND name = @name;
