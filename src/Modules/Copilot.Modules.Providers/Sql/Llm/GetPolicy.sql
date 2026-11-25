-- copilot:query GetPolicy :one
SELECT allow_user_keys, allow_instance_fallback FROM llm.byok_policy WHERE workspace_id = @workspace_id;
