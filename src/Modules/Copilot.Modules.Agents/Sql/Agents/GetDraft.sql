-- copilot:query GetDraft :one
SELECT id, key, version, state, name, description, spec::text AS spec, updated_at, published_at
FROM agents.definitions WHERE workspace_id = @workspace_id AND key = @key AND state = 'draft';
