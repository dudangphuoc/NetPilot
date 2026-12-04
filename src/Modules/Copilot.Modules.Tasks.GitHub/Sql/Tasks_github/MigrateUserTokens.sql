-- copilot:query MigrateUserTokens :scalar
-- copilot:no-workspace start-up migrator: sign-ins keep their sealed bytes (owner = user id); an existing sign-in of the connection wins.
WITH moved AS (
    INSERT INTO tasks_github.user_connection_tokens (global_connection_id, user_id, login, tokens, key_version, updated_at)
    SELECT @global_connection_id, t.user_id, t.login, t.tokens, t.key_version, t.updated_at
    FROM tasks_github.workspace_user_tokens t WHERE t.workspace_id = @workspace_id
    ON CONFLICT (global_connection_id, user_id) DO NOTHING
    RETURNING 1)
SELECT count(*)::int FROM moved;
