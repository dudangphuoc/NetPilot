-- copilot:query ItemRefsExist :scalar
-- True when the project and the assignee (each optional) belong to the workspace.
SELECT (@project_id::uuid IS NULL OR EXISTS (SELECT 1 FROM tasks.projects WHERE workspace_id = @workspace_id AND id = @project_id))
   AND (@assignee_person_id::uuid IS NULL
        OR EXISTS (SELECT 1 FROM tasks.people WHERE workspace_id = @workspace_id AND id = @assignee_person_id));
