-- copilot:query WorkflowList :many
SELECT id, project_id, trigger, (action->>'set_field')::uuid AS field_id, (action->>'option_id')::uuid AS option_id, enabled, updated_at
FROM tasks.project_workflows WHERE workspace_id = @workspace_id AND project_id = @project_id
ORDER BY trigger;
