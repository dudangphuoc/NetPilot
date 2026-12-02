-- copilot:query ContextConnectorItems :many
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
-- Items a connector owns in a pack, shaped as connector sources (C-56 D21): path is the external id, no file.
SELECT i.id, i.path AS external_id, i.external_version AS version, i.content_sha256 AS document_sha256, 'ready' AS status,
       '00000000-0000-0000-0000-000000000000'::uuid AS file_id, '00000000-0000-0000-0000-000000000000'::uuid AS created_by
FROM knowledge.context_items i
WHERE i.pack_id = @pack_id AND i.connector_id = @connector_id AND i.deleted_at IS NULL
ORDER BY i.path COLLATE "C"
LIMIT @limit;
