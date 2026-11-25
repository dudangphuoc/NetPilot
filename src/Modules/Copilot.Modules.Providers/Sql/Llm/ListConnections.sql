-- copilot:query ListConnections :many
SELECT id, owner_kind, workspace_id, user_id, name, protocol, provider_type, endpoint, key_hint, default_model, created_at, rotated_at
FROM llm.connections
WHERE deleted_at IS NULL
  AND ((owner_kind = 'instance' AND @include_instance)
    OR (owner_kind = 'workspace' AND workspace_id = @workspace_id)
    OR (owner_kind = 'user' AND user_id = @user_id))
ORDER BY owner_kind, name;
