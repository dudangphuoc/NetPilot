-- copilot:query GraphNodes :many
-- Best connected entities matching the filters (empty @types = every type; @query = name contains, case-insensitive;
-- @source_id = extracted from that source). Degree counts every relation of the entity in the workspace.
WITH deg AS (
    SELECT id, count(*)::int AS degree
    FROM (SELECT from_id AS id FROM knowledge.relations WHERE workspace_id = @workspace_id
          UNION ALL SELECT to_id FROM knowledge.relations WHERE workspace_id = @workspace_id) x
    GROUP BY id)
SELECT e.key, e.name, e.type, coalesce(d.degree, 0) AS degree
FROM knowledge.entities e LEFT JOIN deg d ON d.id = e.id
WHERE e.workspace_id = @workspace_id
  AND (cardinality(@types::text[]) = 0 OR e.type = ANY(@types::text[]))
  AND (@query::text = '' OR strpos(lower(e.name), lower(@query::text)) > 0)
  AND (@source_id::uuid IS NULL OR EXISTS (SELECT 1 FROM knowledge.entity_sources s
                                           WHERE s.workspace_id = @workspace_id AND s.entity_id = e.id AND s.source_id = @source_id::uuid))
ORDER BY coalesce(d.degree, 0) DESC, e.key
LIMIT @limit;
