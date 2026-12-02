-- copilot:query GraphFocusNodes :many
-- The entity @focus (by key) and its neighbours up to two hops, focus first, then by degree.
WITH RECURSIVE walk (id, depth) AS (
    SELECT e.id, 0 FROM knowledge.entities e WHERE e.workspace_id = @workspace_id AND e.key = @focus
    UNION
    SELECT n.id, w.depth + 1
    FROM walk w
    CROSS JOIN LATERAL (SELECT r.to_id AS id FROM knowledge.relations r WHERE r.workspace_id = @workspace_id AND r.from_id = w.id
                        UNION SELECT r.from_id FROM knowledge.relations r WHERE r.workspace_id = @workspace_id AND r.to_id = w.id) n
    WHERE w.depth < 2),
picked AS (SELECT DISTINCT id FROM walk),
deg AS (
    SELECT id, count(*)::int AS degree
    FROM (SELECT r.from_id AS id FROM knowledge.relations r WHERE r.workspace_id = @workspace_id AND r.from_id IN (SELECT id FROM picked)
          UNION ALL SELECT r.to_id FROM knowledge.relations r WHERE r.workspace_id = @workspace_id AND r.to_id IN (SELECT id FROM picked)) x
    GROUP BY id)
SELECT e.key, e.name, e.type, coalesce(d.degree, 0) AS degree
FROM picked p
JOIN knowledge.entities e ON e.workspace_id = @workspace_id AND e.id = p.id
LEFT JOIN deg d ON d.id = e.id
ORDER BY e.key = @focus DESC, coalesce(d.degree, 0) DESC, e.key
LIMIT @limit;
