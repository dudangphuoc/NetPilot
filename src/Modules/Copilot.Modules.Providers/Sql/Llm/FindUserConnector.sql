-- copilot:query FindUserConnector :one
-- copilot:no-workspace connectors are owned by a user (CHECK connections_connector_user_only)
SELECT id, key_hint FROM llm.connections
WHERE owner_kind = 'user' AND user_id = @user_id AND provider_type = @provider_type AND deleted_at IS NULL
ORDER BY created_at DESC LIMIT 1;
