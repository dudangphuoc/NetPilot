-- copilot:query InsertItemEvents :exec
INSERT INTO tasks.item_events (id, item_id, workspace_id, field, old, new, source, actor_person_id, at)
SELECT e.id, @item_id, @workspace_id, e.field, e.old::jsonb, e.new::jsonb, @source, @actor_person_id, @at
FROM unnest(@ids::uuid[], @fields::text[], @olds::text[], @news::text[]) AS e(id, field, old, new);
