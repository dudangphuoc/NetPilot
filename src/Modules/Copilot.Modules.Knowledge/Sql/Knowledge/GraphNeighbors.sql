-- copilot:query GraphNeighbors :many
-- Facts around entities whose key contains a search term (@patterns are LIKE patterns): one hop both ways.
WITH hit AS MATERIALIZED (
    SELECT DISTINCT m.id
    FROM unnest(@patterns::text[]) AS p(pattern)
    CROSS JOIN LATERAL (SELECT e.id FROM knowledge.entities e
                        WHERE e.workspace_id = @workspace_id AND e.key LIKE p.pattern LIMIT 20) m
    LIMIT 20),
rel AS (
    SELECT r.from_id, r.type, r.to_id FROM knowledge.relations r
    WHERE r.workspace_id = @workspace_id AND r.from_id IN (SELECT id FROM hit)
    UNION
    SELECT r.from_id, r.type, r.to_id FROM knowledge.relations r
    WHERE r.workspace_id = @workspace_id AND r.to_id IN (SELECT id FROM hit))
SELECT DISTINCT f.name AS from_name, rel.type, t.name AS to_name
FROM rel
JOIN knowledge.entities f ON f.workspace_id = @workspace_id AND f.id = rel.from_id
JOIN knowledge.entities t ON t.workspace_id = @workspace_id AND t.id = rel.to_id
LIMIT 30;
