-- copilot:query UpsertEntities :exec
-- Entities found in one batch of a source: insert or rename by (workspace, key), then link each to the source.
WITH up AS (
    INSERT INTO knowledge.entities (workspace_id, id, key, name, type, created_at, updated_at)
    SELECT @workspace_id, e.id, e.key, e.name, e.type, @now, @now
    FROM unnest(@ids::uuid[], @keys::text[], @names::text[], @types::text[]) AS e(id, key, name, type)
    ON CONFLICT (workspace_id, key) DO UPDATE SET name = EXCLUDED.name, type = EXCLUDED.type, updated_at = EXCLUDED.updated_at
    RETURNING id)
INSERT INTO knowledge.entity_sources (workspace_id, entity_id, source_id)
SELECT @workspace_id, up.id, @source_id FROM up
ON CONFLICT DO NOTHING;
