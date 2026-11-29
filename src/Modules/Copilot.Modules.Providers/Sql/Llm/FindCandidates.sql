-- copilot:query FindCandidates :many
-- Eligible connections for a call, most specific owner first (user → workspace → instance, C-18). The model for the
-- tier comes from llm.models, else the connection's default model. With @model (the user picked one) only connections
-- offering that model are returned, whatever its tier. The BYOK policy is applied by the resolver.
SELECT c.id, c.owner_kind, c.provider_type, c.endpoint, c.secret, c.key_version,
       coalesce(m.model, c.default_model) AS model, c.rotated_at, m.max_state_tokens, m.rpm_limit, m.input_price, m.output_price
FROM llm.connections c
LEFT JOIN LATERAL (
    SELECT model, max_state_tokens, rpm_limit, input_price, output_price FROM llm.models
    WHERE connection_id = c.id AND available
      AND (CASE WHEN @model::text IS NULL THEN tier = @tier ELSE model = @model END)
    ORDER BY model LIMIT 1) m ON true
WHERE c.deleted_at IS NULL AND c.protocol = @protocol
  AND (@only_connection::uuid IS NULL OR c.id = @only_connection)
  AND (@model::text IS NULL OR m.model IS NOT NULL OR c.default_model = @model)
  AND (c.owner_kind = 'instance'
    OR (c.owner_kind = 'workspace' AND c.workspace_id = @workspace_id)
    OR (c.owner_kind = 'user' AND c.user_id = @user_id))
ORDER BY CASE c.owner_kind WHEN 'user' THEN 0 WHEN 'workspace' THEN 1 ELSE 2 END, c.created_at;
