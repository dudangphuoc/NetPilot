-- copilot:query ListEnvironments :many
SELECT name, settings::text AS settings, updated_by, updated_at, promoted_at FROM agents.environments WHERE workspace_id = @workspace_id ORDER BY name;
