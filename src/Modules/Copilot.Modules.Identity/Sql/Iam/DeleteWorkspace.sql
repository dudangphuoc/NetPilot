-- copilot:query DeleteWorkspace :exec
-- Soft delete: the workspace disappears from lists and memberships; its data stays for audit.
UPDATE iam.workspaces SET deleted_at = @now WHERE id = @workspace_id AND deleted_at IS NULL;
