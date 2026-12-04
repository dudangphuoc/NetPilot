-- copilot:query PortfolioGitHubPeople :many
-- copilot:no-workspace people with a GitHub login in the workspaces of @project_ids the caller @user_id is a member of (plan 13 D31):
-- maps merged PR authors to a person for the QA rework metric.
SELECT p.id AS project_id, pe.id AS person_id, pe.user_id, pe.display_name, pe.github_login
FROM tasks.project_members m
JOIN tasks.projects p ON p.id = m.project_id
JOIN tasks.people pe ON pe.workspace_id = p.workspace_id
WHERE m.user_id = @user_id AND m.project_id = ANY(@project_ids) AND pe.github_login IS NOT NULL
LIMIT 20000;
