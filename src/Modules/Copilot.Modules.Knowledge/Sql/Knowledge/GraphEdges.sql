-- copilot:query GraphEdges :many
-- Relations between the chosen entities, one row per (from, to, type) with one of its sources.
WITH sel AS MATERIALIZED (
    SELECT e.id, e.key FROM knowledge.entities e WHERE e.workspace_id = @workspace_id AND e.key = ANY(@keys::text[]))
SELECT DISTINCT ON (r.from_id, r.to_id, r.type) f.key AS "from", t.key AS "to", r.type, r.source_id
FROM knowledge.relations r
JOIN sel f ON f.id = r.from_id
JOIN sel t ON t.id = r.to_id
WHERE r.workspace_id = @workspace_id
ORDER BY r.from_id, r.to_id, r.type, r.source_id;
