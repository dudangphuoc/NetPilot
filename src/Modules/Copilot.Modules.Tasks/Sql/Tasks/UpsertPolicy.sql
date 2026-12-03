-- copilot:query UpsertPolicy :exec
INSERT INTO tasks.feature_policies (workspace_id, feature, enabled, settings, updated_by, updated_at)
VALUES (@workspace_id, @feature, @enabled, @settings::jsonb, @updated_by, @now)
ON CONFLICT (workspace_id, feature) DO UPDATE SET enabled = EXCLUDED.enabled, settings = EXCLUDED.settings,
    updated_by = EXCLUDED.updated_by, updated_at = EXCLUDED.updated_at;
