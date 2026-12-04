-- copilot:query PublicItems :many
-- Items of a published project (plan 13 D26). number is the 1-based rank by (created_at, id) inside the project; uuids, keys and people ids stay
-- private. Names that look like an email are dropped. Values of fields with public_hidden are left out. @number null = every item.
WITH n AS (
    SELECT i.id, i.workspace_id, i.title, i.description, i.status, i.status_category, i.assignee_person_id, i.deleted_remote_at, i.deleted_at, i.created_at, i.updated_at,
           (row_number() OVER (ORDER BY i.created_at, i.id))::int AS number
    FROM tasks.projects p
    JOIN tasks.items i ON i.workspace_id = p.workspace_id AND i.project_id = p.id
    WHERE p.public_slug = @slug AND p.published_at IS NOT NULL)
SELECT n.number, n.title, n.description AS body, n.status, n.status_category = 'done' AS closed, n.created_at, n.updated_at,
       CASE WHEN n.status_category = 'done' THEN (SELECT max(ev.at) FROM tasks.item_events ev
            WHERE ev.workspace_id = n.workspace_id AND ev.item_id = n.id AND ev.field = 'status_category' AND ev.new #>> '{}' = 'done') END AS closed_at,
       CASE WHEN strpos(pe.display_name, '@') = 0 THEN pe.display_name END AS assignee,
       COALESCE((SELECT jsonb_object_agg(pf.name, COALESCE(o.name, v.text_value, trim_scale(v.number_value)::text, v.date_value::text))
                 FROM tasks.item_field_values v
                 JOIN tasks.project_fields pf ON pf.workspace_id = v.workspace_id AND pf.id = v.field_id
                 LEFT JOIN tasks.field_options o ON o.workspace_id = v.workspace_id AND o.id = v.option_id
                 WHERE v.workspace_id = n.workspace_id AND v.item_id = n.id AND NOT pf.public_hidden), '{}'::jsonb)::text AS fields
FROM n
LEFT JOIN tasks.people pe ON pe.workspace_id = n.workspace_id AND pe.id = n.assignee_person_id
WHERE n.deleted_remote_at IS NULL AND n.deleted_at IS NULL AND (@number::int IS NULL OR n.number = @number::int)
ORDER BY n.number
LIMIT 2000;
