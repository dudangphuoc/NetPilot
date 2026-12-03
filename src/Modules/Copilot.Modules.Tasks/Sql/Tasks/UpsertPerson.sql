-- copilot:query UpsertPerson :exec
INSERT INTO tasks.people (id, workspace_id, user_id, display_name, email, jira_account_id, github_login, created_at, updated_at)
VALUES (@id, @workspace_id, @user_id, @display_name, @email, @jira_account_id, @github_login, @now, @now)
ON CONFLICT (id) DO UPDATE SET user_id = EXCLUDED.user_id, display_name = EXCLUDED.display_name, email = EXCLUDED.email,
    jira_account_id = EXCLUDED.jira_account_id, github_login = EXCLUDED.github_login, updated_at = EXCLUDED.updated_at
WHERE tasks.people.workspace_id = EXCLUDED.workspace_id;
