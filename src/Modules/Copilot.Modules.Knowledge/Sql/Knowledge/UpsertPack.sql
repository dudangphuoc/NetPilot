-- copilot:query UpsertPack :scalar
-- Writes the pack of a source and returns the object key of the pack it replaced (NULL when none or inline).
WITH old AS (SELECT blob_key FROM knowledge.packs WHERE workspace_id = @workspace_id AND source_id = @source_id FOR UPDATE),
up AS (
    INSERT INTO knowledge.packs (workspace_id, source_id, content_hash, chunks, bytes, blob_key, content, created_at)
    VALUES (@workspace_id, @source_id, @content_hash, @chunks, @bytes, @blob_key::text, @content::bytea, @now)
    ON CONFLICT (workspace_id, source_id) DO UPDATE
    SET content_hash = EXCLUDED.content_hash, chunks = EXCLUDED.chunks, bytes = EXCLUDED.bytes, blob_key = EXCLUDED.blob_key,
        content = EXCLUDED.content, created_at = EXCLUDED.created_at
    RETURNING 1)
SELECT (SELECT blob_key FROM old) FROM up;
