-- copilot:query ProjectJoinRequestInsert :exec
-- copilot:no-workspace one request to join a project, waiting for an owner/admin (plan 13 D8).
INSERT INTO tasks.project_join_requests (id, project_id, user_id, role, message, created_at, expires_at)
VALUES (@id, @project_id, @user_id, @role, @message, @now, @expires_at);
