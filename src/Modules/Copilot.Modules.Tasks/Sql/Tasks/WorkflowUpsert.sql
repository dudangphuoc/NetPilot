-- copilot:query WorkflowUpsert :exec
INSERT INTO tasks.project_workflows (id, workspace_id, project_id, trigger, action, enabled, updated_at)
VALUES (@id, @workspace_id, @project_id, @trigger, jsonb_build_object('set_field', @field_id::uuid, 'option_id', @option_id::uuid), @enabled, @now)
ON CONFLICT (project_id, trigger) DO UPDATE SET action = excluded.action, enabled = excluded.enabled, updated_at = excluded.updated_at
WHERE tasks.project_workflows.workspace_id = @workspace_id;
