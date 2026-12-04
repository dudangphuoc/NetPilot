-- copilot:query InsertDeleteEvents :exec
INSERT INTO tasks.item_events (id, item_id, workspace_id, field, old, new, source, actor_person_id, at)
SELECT e.id, e.item_id, @workspace_id, 'deleted_at', 'null'::jsonb, to_jsonb(@at::timestamptz), @source, @actor_person_id, @at
FROM unnest(@ids::uuid[], @item_ids::uuid[]) AS e(id, item_id);
