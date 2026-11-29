-- copilot:query ListModelChoices :many
-- copilot:no-workspace connections the caller may use: own (user), the workspace's and the instance's (policy applied by the handler)
-- Chat models a user can pick for a turn: each connection's tier models and its default model.
SELECT DISTINCT c.owner_kind, c.name AS connection, coalesce(m.model, c.default_model) AS model, coalesce(m.tier, 'standard') AS tier
FROM llm.connections c
LEFT JOIN llm.models m ON m.connection_id = c.id AND m.available AND m.tier <> 'decision'
WHERE c.deleted_at IS NULL AND c.protocol = 'chat'
  AND (c.owner_kind = 'instance'
    OR (c.owner_kind = 'workspace' AND c.workspace_id = @workspace_id)
    OR (c.owner_kind = 'user' AND c.user_id = @user_id))
ORDER BY 3;
