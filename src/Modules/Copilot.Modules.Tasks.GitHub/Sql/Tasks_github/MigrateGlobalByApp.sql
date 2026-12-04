-- copilot:query MigrateGlobalByApp :scalar
-- copilot:no-workspace start-up migrator: Apps are merged by App ID.
SELECT id FROM tasks_github.global_connections WHERE kind = 'app' AND app_id = @app_id ORDER BY updated_at, id LIMIT 1;
