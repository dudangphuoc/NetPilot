-- copilot:query WorkflowStep :one
-- No row when the item has no project, the workflow is missing or disabled, or its field was deleted.
SELECT f.id AS field_id, f.kind, (w.action->>'option_id')::uuid AS option_id, o.name AS option_name, o.category AS option_category,
       s.id IS NOT NULL AS sprint_exists
FROM tasks.items i
JOIN tasks.project_workflows w ON w.workspace_id = i.workspace_id AND w.project_id = i.project_id AND w.trigger = @trigger AND w.enabled
JOIN tasks.project_fields f ON f.workspace_id = w.workspace_id AND f.project_id = w.project_id AND f.id = (w.action->>'set_field')::uuid
LEFT JOIN tasks.field_options o ON o.workspace_id = f.workspace_id AND o.field_id = f.id AND o.id = (w.action->>'option_id')::uuid
LEFT JOIN tasks.sprints s ON s.workspace_id = f.workspace_id AND s.field_id = f.id AND s.id = (w.action->>'option_id')::uuid
WHERE i.workspace_id = @workspace_id AND i.id = @item_id;
