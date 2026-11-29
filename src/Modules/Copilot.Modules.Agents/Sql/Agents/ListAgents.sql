-- copilot:query ListAgents :many
SELECT key,
       (array_agg(name ORDER BY version DESC))[1] AS name,
       max(version) FILTER (WHERE published_at IS NOT NULL) AS published_version,
       max(version) FILTER (WHERE state = 'draft') AS draft_version,
       max(updated_at) AS updated_at
FROM agents.definitions WHERE workspace_id = @workspace_id GROUP BY key ORDER BY key;
