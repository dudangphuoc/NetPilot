-- copilot:query WorkflowTransitionsReplace :exec
-- Empty arrays clear the restriction (any status to any status).
WITH gone AS (
    DELETE FROM tasks.status_transitions WHERE workspace_id = @workspace_id AND project_id = @project_id
)
INSERT INTO tasks.status_transitions (workspace_id, project_id, from_option_id, to_option_id)
SELECT @workspace_id, @project_id, t.from_id, t.to_id
FROM unnest(@from_ids::uuid[], @to_ids::uuid[]) AS t(from_id, to_id)
ON CONFLICT DO NOTHING;
