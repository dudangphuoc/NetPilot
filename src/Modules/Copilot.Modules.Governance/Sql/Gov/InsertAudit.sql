-- copilot:query InsertAudit :exec
INSERT INTO gov.audit (id, at, workspace_id, actor, action, target, detail) VALUES (@id, @at, @workspace_id, @actor, @action, @target, @detail::jsonb);
