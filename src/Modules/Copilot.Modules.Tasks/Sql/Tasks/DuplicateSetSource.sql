-- copilot:query DuplicateSetSource :exec
UPDATE tasks.projects SET source_project_id = @source_project_id WHERE workspace_id = @workspace_id AND id = @id;
