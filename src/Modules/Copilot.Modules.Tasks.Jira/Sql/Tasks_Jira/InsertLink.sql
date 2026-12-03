-- copilot:query InsertLink :exec
INSERT INTO tasks_jira.links (id, workspace_id, connection_id, jira_id, jira_key, item_id, jira_updated, base, synced_at)
VALUES (@id, @workspace_id, @connection_id, @jira_id, @jira_key, @item_id, @jira_updated, @base_json::jsonb, @now);
