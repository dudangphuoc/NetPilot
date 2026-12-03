-- copilot:query ProjectDeleteWorkspace :exec
-- Deleting a project soft-deletes its hidden workspace, like DeleteWorkspace; only kind = 'project' rows are touched.
UPDATE iam.workspaces SET deleted_at = @now WHERE id = @workspace_id AND kind = 'project' AND deleted_at IS NULL;
