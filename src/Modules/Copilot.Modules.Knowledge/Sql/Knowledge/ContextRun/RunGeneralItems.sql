-- copilot:query RunGeneralItems :many
-- Auto-injected context items the caller can see (C-56 D5, D15): live, not stale, from auto_inject packs.
-- At most @limit rows per layer, in path order; layer_total is the full count so "(+n more)" stays exact.
SELECT id, uri, layer, path, kind, title, summary, layer_total
FROM (
    SELECT i.id, 'context://' || p.layer || '/' || p.name || '/' || i.path AS uri, p.layer, i.path, i.kind, i.title, i.summary,
           count(*) OVER (PARTITION BY p.layer) AS layer_total,
           row_number() OVER (PARTITION BY p.layer ORDER BY i.path COLLATE "C", p.name COLLATE "C") AS position
    FROM knowledge.context_packs p
    JOIN knowledge.context_items i ON i.pack_id = p.id AND i.deleted_at IS NULL AND NOT i.stale
    WHERE p.auto_inject
      AND p.deleted_at IS NULL AND (p.layer = 'shared' OR (p.layer = 'workspace' AND p.workspace_id = @workspace_id::uuid)
           OR (p.layer = 'personal' AND p.workspace_id = @workspace_id::uuid AND p.owner_user_id = @user_id))) ranked
WHERE position <= @limit
ORDER BY layer, path COLLATE "C", uri COLLATE "C";
