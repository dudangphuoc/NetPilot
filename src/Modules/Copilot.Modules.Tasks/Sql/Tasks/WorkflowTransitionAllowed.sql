-- copilot:query WorkflowTransitionAllowed :scalar
-- True when the project has no transition rows, when @from is not a status option (legacy value), or when from → to is listed.
WITH opts AS (
    SELECT o.id, lower(o.name) AS name
    FROM tasks.project_fields f JOIN tasks.field_options o ON o.workspace_id = f.workspace_id AND o.field_id = f.id
    WHERE f.workspace_id = @workspace_id AND f.project_id = @project_id AND f.kind = 'status'
)
SELECT NOT EXISTS (SELECT 1 FROM tasks.status_transitions WHERE workspace_id = @workspace_id AND project_id = @project_id)
    OR NOT EXISTS (SELECT 1 FROM opts WHERE name = lower(@from_status))
    OR EXISTS (
        SELECT 1 FROM tasks.status_transitions t
        JOIN opts a ON a.id = t.from_option_id JOIN opts b ON b.id = t.to_option_id
        WHERE t.workspace_id = @workspace_id AND t.project_id = @project_id AND a.name = lower(@from_status) AND b.name = lower(@to_status));
