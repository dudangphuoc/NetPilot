-- copilot:query ContextListVersions :many
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
SELECT v.version, v.kind, v.title, v.summary, '' AS content, v.content_sha256, v.created_by, v.created_at
FROM knowledge.context_item_versions v
WHERE v.item_id = @item_id
ORDER BY v.version DESC;
