-- copilot:query InsertConnection :exec
INSERT INTO llm.connections (id, owner_kind, workspace_id, user_id, name, protocol, provider_type, endpoint, secret, key_version, key_hint,
                             default_model, created_by, created_at, rotated_at)
VALUES (@id, @owner_kind, @workspace_id, @user_id, @name, @protocol, @provider_type, @endpoint, @secret, @key_version, @key_hint,
        @default_model, @created_by, @now, @now);
