-- copilot:query InsertRelations :exec
-- Relations of one batch of a source between entities of the workspace, by key; returns the rows inserted.
INSERT INTO knowledge.relations (workspace_id, from_id, to_id, type, source_id)
SELECT @workspace_id, f.id, t.id, r.type, @source_id
FROM unnest(@from_keys::text[], @types::text[], @to_keys::text[]) AS r(from_key, type, to_key)
JOIN knowledge.entities f ON f.workspace_id = @workspace_id AND f.key = r.from_key
JOIN knowledge.entities t ON t.workspace_id = @workspace_id AND t.key = r.to_key
ON CONFLICT DO NOTHING;
