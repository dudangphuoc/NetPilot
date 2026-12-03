-- copilot:query ProjectAuditInsert :exec
-- copilot:no-workspace one membership event of a project (plan 13 D9).
INSERT INTO tasks.project_access_audit (id, project_id, actor_id, target_user_id, target_email, action, role, created_at)
VALUES (@id, @project_id, @actor_id, @target_user_id, @target_email, @action, @role, @now);
