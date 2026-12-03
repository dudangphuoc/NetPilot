-- copilot:query PublicHiddenFields :many
-- Fields of one project left out of its public page (plan 13 D26).
SELECT f.id FROM tasks.project_fields f
WHERE f.workspace_id = @workspace_id AND f.project_id = @project_id AND f.public_hidden
ORDER BY f.position, f.id;
