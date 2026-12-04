-- copilot:query MigrateGlobalByLogin :scalar
-- copilot:no-workspace start-up migrator: tokens are merged by the login that owns them.
SELECT id FROM tasks_github.global_connections WHERE kind = 'token' AND lower(token_login) = lower(@token_login) ORDER BY updated_at, id LIMIT 1;
