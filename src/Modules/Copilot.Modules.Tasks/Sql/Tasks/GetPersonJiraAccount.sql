-- copilot:query GetPersonJiraAccount :scalar
SELECT jira_account_id FROM tasks.people WHERE workspace_id = @workspace_id AND id = @id;
