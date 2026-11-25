-- copilot:query ListAudit :many
SELECT id, at, actor, action, target, detail::text AS detail FROM gov.audit WHERE workspace_id = @workspace_id ORDER BY at DESC LIMIT @limit;
