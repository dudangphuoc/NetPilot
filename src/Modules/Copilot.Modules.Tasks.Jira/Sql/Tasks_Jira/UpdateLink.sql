-- copilot:query UpdateLink :exec
UPDATE tasks_jira.links SET jira_key = @jira_key, jira_updated = @jira_updated, base = @base_json::jsonb, conflict = @conflict::jsonb,
    synced_at = @now
WHERE workspace_id = @workspace_id AND id = @id;
