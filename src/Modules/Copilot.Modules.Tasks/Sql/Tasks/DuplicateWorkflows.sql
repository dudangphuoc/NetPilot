-- copilot:query DuplicateWorkflows :exec
-- action is {"set_field": <field id>, "option_id": <option id>} (WorkflowUpsert); both ids move to the copies.
INSERT INTO tasks.project_workflows (id, workspace_id, project_id, trigger, action, enabled, updated_at)
SELECT md5(@target_project_id::text || w.id::text)::uuid, @target_workspace_id, @target_project_id, w.trigger,
       jsonb_build_object('set_field', md5(@target_project_id::text || (w.action->>'set_field'))::uuid,
                          'option_id', md5(@target_project_id::text || (w.action->>'option_id'))::uuid),
       w.enabled, @now
FROM tasks.project_workflows w
WHERE w.workspace_id = @source_workspace_id AND w.project_id = @source_project_id
  AND w.action ? 'set_field' AND w.action ? 'option_id';
