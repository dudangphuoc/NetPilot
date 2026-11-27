-- copilot:query UpdateWorkspace :exec
UPDATE iam.workspaces SET slug = @slug, name = @name WHERE id = @workspace_id AND deleted_at IS NULL;
