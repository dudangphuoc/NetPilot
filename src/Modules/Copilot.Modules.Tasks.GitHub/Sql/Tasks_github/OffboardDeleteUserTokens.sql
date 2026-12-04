-- copilot:query OffboardDeleteUserTokens :exec
-- copilot:no-workspace offboarding: drops every GitHub sign-in token of @user_id, global, per workspace and the legacy instance one (plan 13 D18).
WITH g AS (DELETE FROM tasks_github.user_connection_tokens WHERE user_id = @user_id),
     w AS (DELETE FROM tasks_github.workspace_user_tokens WHERE user_id = @user_id)
DELETE FROM tasks_github.user_tokens WHERE user_id = @user_id;
