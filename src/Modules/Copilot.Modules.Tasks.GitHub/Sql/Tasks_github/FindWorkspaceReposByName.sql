-- copilot:query FindWorkspaceReposByName :many
-- A delivery signed with the webhook secret of one workspace (App or token mode) reaches only that workspace's repo of that name.
SELECT workspace_id, id FROM tasks_github.repos
WHERE workspace_id = @workspace_id AND lower(owner) = lower(@owner) AND lower(name) = lower(@name);
