-- copilot:query ContextSkillEntries :many
-- Skill items visible to the scope (C-56 D5, D18 prompts), by URI in byte order, at most 500.
SELECT i.id, p.layer, p.name AS pack, i.path, i.kind, i.title, i.summary, i.version, i.stale, '' AS content
FROM knowledge.context_items i
JOIN knowledge.context_packs p ON p.id = i.pack_id
WHERE i.deleted_at IS NULL AND i.kind = 'skill' AND p.deleted_at IS NULL AND (p.layer = 'shared' OR (p.layer = 'workspace' AND p.workspace_id = @workspace_id) OR (p.layer = 'personal' AND p.workspace_id = @workspace_id AND p.owner_user_id = @user_id))
ORDER BY ('context://' || p.layer || '/' || p.name || '/' || i.path) COLLATE "C"
LIMIT 500;
