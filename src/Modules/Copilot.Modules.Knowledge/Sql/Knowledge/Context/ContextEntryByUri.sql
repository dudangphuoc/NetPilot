-- copilot:query ContextEntryByUri :one
-- One live item by its URI parts among packs visible to the scope (C-56 D5, D6).
SELECT i.id, p.layer, p.name AS pack, i.path, i.kind, i.title, i.summary, i.version, i.stale, i.content
FROM knowledge.context_items i
JOIN knowledge.context_packs p ON p.id = i.pack_id
WHERE i.deleted_at IS NULL AND p.deleted_at IS NULL AND (p.layer = 'shared' OR (p.layer = 'workspace' AND p.workspace_id = @workspace_id) OR (p.layer = 'personal' AND p.workspace_id = @workspace_id AND p.owner_user_id = @user_id))
  AND p.layer = @layer AND p.name = @pack AND i.path = @path;
