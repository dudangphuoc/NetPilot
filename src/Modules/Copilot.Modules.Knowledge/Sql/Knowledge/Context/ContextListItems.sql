-- copilot:query ContextListItems :many
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
-- Keyset page by path (byte order); query matches path or title, case-insensitive. Content is not returned.
SELECT i.id, i.pack_id, i.path, i.kind, i.kind_manual, i.title, i.summary, i.summary_manual, i.summary_source_sha256, '' AS content, i.content_sha256, i.version,
       i.external_version, i.connector_id, i.embed_status, i.embed_error, i.last_used_at, i.stale, i.created_at, i.updated_at
FROM knowledge.context_items i
WHERE i.pack_id = @pack_id AND i.deleted_at IS NULL
  AND (@kind = '' OR i.kind = @kind)
  AND (@query = '' OR strpos(lower(i.path), lower(@query)) > 0 OR strpos(lower(i.title), lower(@query)) > 0)
  AND i.path COLLATE "C" > @after COLLATE "C"
ORDER BY i.path COLLATE "C"
LIMIT @limit;
