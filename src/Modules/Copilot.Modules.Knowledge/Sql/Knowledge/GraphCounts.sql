-- copilot:query GraphCounts :one
SELECT (SELECT count(*) FROM knowledge.entities WHERE workspace_id = @workspace_id)::int AS entities,
       (SELECT count(*) FROM knowledge.relations WHERE workspace_id = @workspace_id)::int AS relations;
