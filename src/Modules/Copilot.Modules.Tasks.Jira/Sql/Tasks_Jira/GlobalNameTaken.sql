-- copilot:query GlobalNameTaken :scalar
-- copilot:no-workspace names are unique per instance.
SELECT EXISTS (SELECT 1 FROM tasks_jira.global_connections WHERE lower(name) = lower(@name) AND id <> @id);
