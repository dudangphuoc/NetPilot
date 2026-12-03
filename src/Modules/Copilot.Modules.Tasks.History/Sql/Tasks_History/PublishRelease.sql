-- copilot:query PublishRelease :scalar
-- Freezes the draft as the next revision of its version (D22); null when the row is not a draft any more.
UPDATE tasks_history.releases r
SET status = 'published',
    revision = (SELECT coalesce(max(p.revision), 0) + 1 FROM tasks_history.releases p
                WHERE p.workspace_id = @workspace_id AND (p.project_id = r.project_id OR (p.project_id IS NULL AND r.project_id IS NULL)) AND p.version = r.version AND p.status = 'published'),
    published_by = @user_id, published_at = @now, updated_at = @now
WHERE r.workspace_id = @workspace_id AND r.id = @id AND r.status = 'draft'
RETURNING r.revision;
