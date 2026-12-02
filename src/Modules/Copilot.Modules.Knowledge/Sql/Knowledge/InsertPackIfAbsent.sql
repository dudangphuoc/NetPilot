-- copilot:query InsertPackIfAbsent :exec
-- A pack rebuilt from the old store while moving: never replaces a pack written meanwhile by processing the source.
INSERT INTO knowledge.packs (workspace_id, source_id, content_hash, chunks, bytes, blob_key, content, created_at)
VALUES (@workspace_id, @source_id, @content_hash, @chunks, @bytes, @blob_key::text, @content::bytea, @now)
ON CONFLICT (workspace_id, source_id) DO NOTHING;
