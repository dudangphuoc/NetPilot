-- copilot:query UpsertReleaseDraft :scalar
-- One draft per (project, version): saving again replaces its content and keeps its id.
INSERT INTO tasks_history.releases (id, workspace_id, project_id, version, revision, status, title, body, pr_refs, item_refs, manual_notes,
    range_from, range_to, created_by, created_at, updated_at)
VALUES (@id, @workspace_id, @project_id, @version, 0, 'draft', @title, @body, @pr_refs::jsonb, @item_refs::jsonb, @manual_notes,
    @range_from, @range_to, @user_id, @now, @now)
ON CONFLICT (workspace_id, project_id, version) WHERE status = 'draft' DO UPDATE SET title = EXCLUDED.title, body = EXCLUDED.body,
    pr_refs = EXCLUDED.pr_refs, item_refs = EXCLUDED.item_refs, manual_notes = EXCLUDED.manual_notes, range_from = EXCLUDED.range_from,
    range_to = EXCLUDED.range_to, updated_at = EXCLUDED.updated_at
RETURNING id;
