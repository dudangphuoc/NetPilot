-- copilot:query FieldOptionsReplace :exec
-- Keeps the ids of options that stay; removes the others (their values go with them).
WITH gone AS (
    DELETE FROM tasks.field_options WHERE workspace_id = @workspace_id AND field_id = @field_id AND id <> ALL (@ids::uuid[])
)
INSERT INTO tasks.field_options (id, workspace_id, field_id, name, color, category, position)
SELECT i.id, @workspace_id, @field_id, i.name, i.color, i.category, i.position::int
FROM unnest(@ids::uuid[], @names::text[], @colors::text[], @categories::text[]) WITH ORDINALITY AS i(id, name, color, category, position)
ON CONFLICT (id) DO UPDATE SET name = excluded.name, color = excluded.color, category = excluded.category, position = excluded.position
WHERE tasks.field_options.workspace_id = @workspace_id AND tasks.field_options.field_id = @field_id;
