-- copilot:query GetPublished :one
-- Latest published version, or the given version if it was ever published (published rows are immutable).
SELECT id, key, version, state, name, description, spec::text AS spec, updated_at, published_at
FROM agents.definitions
WHERE workspace_id = @workspace_id AND key = @key AND published_at IS NOT NULL
  AND (@version::int IS NULL OR version = @version)
ORDER BY version DESC LIMIT 1;
