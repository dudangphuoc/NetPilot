-- copilot:query SetReleaseDraftBody :exec
-- At publish the release body becomes the "changes" document (D25).
UPDATE tasks_history.releases
SET body = @body, updated_at = @now
WHERE workspace_id = @workspace_id AND id = @id AND status = 'draft';
