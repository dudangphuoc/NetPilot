-- copilot:query DeleteSourceGraph :exec
-- Drops a source's relations and entity links, then its entities that no other source links or relates
-- (every statement sees the same snapshot, so rows of this source are excluded explicitly).
WITH rel AS (
    DELETE FROM knowledge.relations WHERE workspace_id = @workspace_id AND source_id = @source_id),
link AS (
    DELETE FROM knowledge.entity_sources WHERE workspace_id = @workspace_id AND source_id = @source_id RETURNING entity_id)
DELETE FROM knowledge.entities e
WHERE e.workspace_id = @workspace_id AND e.id IN (SELECT entity_id FROM link)
  AND NOT EXISTS (SELECT 1 FROM knowledge.entity_sources x
                  WHERE x.workspace_id = @workspace_id AND x.entity_id = e.id AND x.source_id <> @source_id)
  AND NOT EXISTS (SELECT 1 FROM knowledge.relations r
                  WHERE r.workspace_id = @workspace_id AND r.from_id = e.id AND r.source_id <> @source_id)
  AND NOT EXISTS (SELECT 1 FROM knowledge.relations r
                  WHERE r.workspace_id = @workspace_id AND r.to_id = e.id AND r.source_id <> @source_id);
