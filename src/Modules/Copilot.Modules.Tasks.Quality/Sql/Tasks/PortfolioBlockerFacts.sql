-- copilot:query PortfolioBlockerFacts :many
-- copilot:no-workspace open items with Health At risk or Late in @project_ids the caller @user_id is a member of (plan 13 D31);
-- since = last change of the Health value, or the item's updated_at when no event exists. Joins keep workspace_id.
SELECT i.id AS item_id, p.id AS project_id, p.key AS project_key, p.name AS project_name, i.assignee_person_id AS person_id,
       pe.user_id AS assignee_user_id, pe.display_name AS assignee_name,
       coalesce((SELECT max(ev.at) FROM tasks.item_events ev
                 WHERE ev.workspace_id = i.workspace_id AND ev.item_id = i.id AND ev.field = 'field:' || h.field_id::text), i.updated_at) AS since
FROM tasks.project_members m
JOIN tasks.projects p ON p.id = m.project_id
JOIN tasks.items i ON i.workspace_id = p.workspace_id AND i.project_id = p.id
JOIN LATERAL (SELECT f.id AS field_id, o.name
              FROM tasks.project_fields f
              JOIN tasks.item_field_values v ON v.workspace_id = f.workspace_id AND v.field_id = f.id AND v.item_id = i.id
              JOIN tasks.field_options o ON o.workspace_id = v.workspace_id AND o.id = v.option_id
              WHERE f.workspace_id = i.workspace_id AND f.project_id = i.project_id AND lower(f.name) = 'health' AND f.kind = 'single_select'
              LIMIT 1) h ON true
LEFT JOIN tasks.people pe ON pe.workspace_id = i.workspace_id AND pe.id = i.assignee_person_id
WHERE m.user_id = @user_id AND m.project_id = ANY(@project_ids) AND i.status_category <> 'done' AND i.deleted_remote_at IS NULL AND i.deleted_at IS NULL
  AND h.name IN ('At risk', 'Late')
LIMIT 20000;
