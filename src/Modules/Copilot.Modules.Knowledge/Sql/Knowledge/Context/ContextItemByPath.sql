-- copilot:query ContextItemByPath :one
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
SELECT i.id, i.pack_id, i.path, i.kind, i.kind_manual, i.title, i.summary, i.summary_manual, i.summary_source_sha256, i.content, i.content_sha256, i.version,
       i.external_version, i.connector_id, i.embed_status, i.embed_error, i.last_used_at, i.stale, i.created_at, i.updated_at
FROM knowledge.context_items i
WHERE i.pack_id = @pack_id AND i.path = @path AND i.deleted_at IS NULL;
