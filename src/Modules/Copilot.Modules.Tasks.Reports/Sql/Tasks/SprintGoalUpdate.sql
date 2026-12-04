-- copilot:query SprintGoalUpdate :exec
UPDATE tasks.sprints SET goal = @goal, updated_at = @now
WHERE workspace_id = @workspace_id AND project_id = @project_id AND id = @sprint_id;
