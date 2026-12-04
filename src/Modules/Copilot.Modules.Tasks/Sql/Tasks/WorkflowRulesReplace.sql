-- copilot:query WorkflowRulesReplace :exec
-- Rules of the workflow editor: one enabled "set status" workflow per trigger. Status rules whose trigger is gone are removed;
-- workflows that set another field stay unless the editor now owns their trigger.
WITH gone AS (
    DELETE FROM tasks.project_workflows
    WHERE workspace_id = @workspace_id AND project_id = @project_id AND (action->>'set_field')::uuid = @field_id AND trigger <> ALL (@triggers::text[])
)
INSERT INTO tasks.project_workflows (id, workspace_id, project_id, trigger, action, enabled, updated_at)
SELECT r.id, @workspace_id, @project_id, r.trigger, jsonb_build_object('set_field', @field_id::uuid, 'option_id', r.option_id), true, @now
FROM unnest(@ids::uuid[], @triggers::text[], @option_ids::uuid[]) AS r(id, trigger, option_id)
ON CONFLICT (project_id, trigger) DO UPDATE SET action = excluded.action, enabled = true, updated_at = excluded.updated_at
WHERE tasks.project_workflows.workspace_id = @workspace_id;
