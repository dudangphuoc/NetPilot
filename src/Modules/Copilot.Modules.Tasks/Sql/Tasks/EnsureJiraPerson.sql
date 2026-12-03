-- copilot:query EnsureJiraPerson :scalar
-- Returns the person holding @jira_account_id, creating one (no user link) when none does; the display name follows Jira.
INSERT INTO tasks.people (id, workspace_id, user_id, display_name, email, jira_account_id, github_login, created_at, updated_at)
VALUES (@id, @workspace_id, NULL, @display_name, @email, @jira_account_id, NULL, @now, @now)
ON CONFLICT (workspace_id, jira_account_id) WHERE jira_account_id IS NOT NULL
DO UPDATE SET display_name = EXCLUDED.display_name, email = coalesce(tasks.people.email, EXCLUDED.email),
    updated_at = CASE WHEN tasks.people.display_name = EXCLUDED.display_name THEN tasks.people.updated_at ELSE EXCLUDED.updated_at END
RETURNING id;
