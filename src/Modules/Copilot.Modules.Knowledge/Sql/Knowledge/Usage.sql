-- copilot:query Usage :one
-- Quota usage of a workspace: chunks of live sources and bytes of their packs, without @exclude_source.
SELECT (SELECT coalesce(sum(chunks), 0) FROM knowledge.sources
        WHERE workspace_id = @workspace_id AND deleted_at IS NULL AND id IS DISTINCT FROM @exclude_source::uuid)::bigint AS chunks,
       (SELECT coalesce(sum(p.bytes), 0) FROM knowledge.packs p JOIN knowledge.sources s ON s.id = p.source_id AND s.deleted_at IS NULL
        WHERE p.workspace_id = @workspace_id AND p.source_id IS DISTINCT FROM @exclude_source::uuid)::bigint AS pack_bytes;
