-- copilot:query LockUserToken :one
SELECT t.login, t.tokens, t.key_version, t.updated_at
FROM tasks_github.user_connection_tokens t JOIN tasks_github.project_bindings b ON b.global_connection_id = t.global_connection_id
WHERE b.workspace_id = @workspace_id AND t.user_id = @user_id
FOR UPDATE OF t;
