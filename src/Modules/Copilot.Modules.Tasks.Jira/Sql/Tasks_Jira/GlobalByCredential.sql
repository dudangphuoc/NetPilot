-- copilot:query GlobalByCredential :scalar
-- copilot:no-workspace start-up migrator: the global connection of the same site and service account, if one exists.
SELECT id FROM tasks_jira.global_connections WHERE lower(base_url) = lower(@base_url) AND lower(auth_email) = lower(@auth_email)
ORDER BY created_at, id LIMIT 1;
