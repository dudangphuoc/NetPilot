-- copilot:query ListReleasesForItem :many
-- Releases (draft and published) whose collected tasks include @item_id, newest change first (D31).
SELECT id, project_id, version, revision, status, title, published_at, updated_at
FROM tasks_history.releases
WHERE workspace_id = @workspace_id
  AND item_refs @> jsonb_build_array(jsonb_build_object('item_id', @item_id::text))
ORDER BY updated_at DESC, id DESC
LIMIT @limit;
