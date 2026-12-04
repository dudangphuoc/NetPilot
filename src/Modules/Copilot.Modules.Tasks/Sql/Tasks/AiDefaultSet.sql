-- copilot:query AiDefaultSet :exec
-- copilot:no-workspace instance-wide default AI provider of Tasks; callers require an integrations admin.
INSERT INTO tasks.ai_default (id, connection_id, model, updated_by, updated_at) VALUES (1, @connection_id, @model, @updated_by, @now)
ON CONFLICT (id) DO UPDATE SET connection_id = EXCLUDED.connection_id, model = EXCLUDED.model, updated_by = EXCLUDED.updated_by,
    updated_at = EXCLUDED.updated_at;
