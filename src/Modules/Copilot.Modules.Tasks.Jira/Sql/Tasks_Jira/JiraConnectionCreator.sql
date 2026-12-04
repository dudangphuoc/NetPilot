-- copilot:query JiraConnectionCreator :scalar
-- Who set up the connection; files downloaded from Jira are owned by this user.
SELECT created_by FROM tasks_jira.connections WHERE workspace_id = @workspace_id AND id = @id;
