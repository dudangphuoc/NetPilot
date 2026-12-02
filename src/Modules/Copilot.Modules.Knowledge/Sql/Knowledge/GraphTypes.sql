-- copilot:query GraphTypes :many
SELECT type, count(*)::int AS count FROM knowledge.entities WHERE workspace_id = @workspace_id
GROUP BY type ORDER BY count(*) DESC, type;
