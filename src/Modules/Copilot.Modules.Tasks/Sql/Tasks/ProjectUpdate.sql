-- copilot:query ProjectUpdate :exec
UPDATE tasks.projects SET name = @name, short_description = @short_description, readme = @readme, default_repo_owner = @default_repo_owner,
       default_repo_name = @default_repo_name, updated_at = @now
WHERE workspace_id = @workspace_id AND id = @id;
