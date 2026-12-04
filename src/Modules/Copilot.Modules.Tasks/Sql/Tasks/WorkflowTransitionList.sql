-- copilot:query WorkflowTransitionList :many
SELECT from_option_id, to_option_id FROM tasks.status_transitions
WHERE workspace_id = @workspace_id AND project_id = @project_id
ORDER BY from_option_id, to_option_id;
