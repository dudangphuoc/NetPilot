-- copilot:query PersonLinkTaken :scalar
-- True when another person of the workspace already holds this user, Jira account or GitHub login.
SELECT EXISTS (SELECT 1 FROM tasks.people
               WHERE workspace_id = @workspace_id AND id <> @id
                 AND ((@user_id::uuid IS NOT NULL AND user_id = @user_id)
                      OR (@jira_account_id::text IS NOT NULL AND jira_account_id = @jira_account_id)
                      OR (@github_login::text IS NOT NULL AND lower(github_login) = lower(@github_login))));
