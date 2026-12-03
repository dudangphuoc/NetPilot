-- copilot:query FindReposByName :many
-- copilot:no-workspace a webhook names an installation and a repo; every workspace that bound both receives the event.
SELECT workspace_id, id FROM tasks_github.repos
WHERE installation_id = @installation_id AND lower(owner) = lower(@owner) AND lower(name) = lower(@name);
