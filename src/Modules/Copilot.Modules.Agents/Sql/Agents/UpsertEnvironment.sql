-- copilot:query UpsertEnvironment :exec
-- @promoted: true when the settings come from promoting another environment.
INSERT INTO agents.environments (workspace_id, name, settings, updated_by, updated_at, promoted_at)
VALUES (@workspace_id, @name, @settings::jsonb, @updated_by, @now, CASE WHEN @promoted THEN @now END)
ON CONFLICT (workspace_id, name) DO UPDATE SET settings = excluded.settings, updated_by = excluded.updated_by, updated_at = excluded.updated_at,
    promoted_at = CASE WHEN @promoted THEN @now ELSE agents.environments.promoted_at END;
