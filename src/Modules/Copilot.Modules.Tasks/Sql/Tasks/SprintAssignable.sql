-- copilot:query SprintAssignable :scalar
-- True when the sprint belongs to the workspace, is not closed and is workspace-wide or of the task's project.
SELECT EXISTS (
    SELECT 1 FROM tasks.sprints
    WHERE workspace_id = @workspace_id AND id = @id AND state <> 'closed' AND (project_id IS NULL OR project_id = @project_id::uuid));
