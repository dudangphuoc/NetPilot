-- copilot:query InsightBreakdown :many
-- @group_kind: status (items.status), option (single select @field_id), iteration (sprint), assignee (person). Empty key = no value.
SELECT k.key, k.label,
       count(*)::int AS total,
       count(*) FILTER (WHERE i.status_category = 'todo')::int AS todo,
       count(*) FILTER (WHERE i.status_category = 'in_progress')::int AS in_progress,
       count(*) FILTER (WHERE i.status_category = 'done')::int AS done
FROM tasks.items i
LEFT JOIN tasks.item_field_values v
       ON @group_kind::text = 'option' AND v.workspace_id = i.workspace_id AND v.item_id = i.id AND v.field_id = @field_id::uuid
LEFT JOIN tasks.field_options o ON o.workspace_id = v.workspace_id AND o.id = v.option_id
LEFT JOIN tasks.sprints s ON @group_kind::text = 'iteration' AND s.workspace_id = i.workspace_id AND s.id = i.sprint_id
LEFT JOIN tasks.people p ON @group_kind::text = 'assignee' AND p.workspace_id = i.workspace_id AND p.id = i.assignee_person_id
CROSS JOIN LATERAL (
    SELECT COALESCE(CASE @group_kind::text WHEN 'status' THEN i.status WHEN 'option' THEN o.id::text
                    WHEN 'iteration' THEN s.id::text ELSE p.id::text END, '') AS key,
           COALESCE(CASE @group_kind::text WHEN 'status' THEN i.status WHEN 'option' THEN o.name
                    WHEN 'iteration' THEN s.name ELSE p.display_name END, '') AS label) k
WHERE i.workspace_id = @workspace_id AND i.project_id = @project_id AND i.deleted_remote_at IS NULL AND i.deleted_at IS NULL
GROUP BY k.key, k.label
ORDER BY total DESC, k.label, k.key;
