-- copilot:query ListPeople :many
SELECT id, user_id, display_name, email, jira_account_id, github_login, updated_at
FROM tasks.people WHERE workspace_id = @workspace_id ORDER BY lower(display_name), id
LIMIT 2000;
