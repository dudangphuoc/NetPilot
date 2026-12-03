-- copilot:query UpsertReleaseDocument :one
-- One document per (release, kind); the trigger refuses it once the release is published. An empty draft_source keeps the old one.
INSERT INTO tasks_history.release_documents (id, workspace_id, release_id, kind, body, draft_source, updated_by, updated_at)
VALUES (@id, @workspace_id, @release_id, @kind, @body, @draft_source::jsonb, @user_id, @now)
ON CONFLICT (release_id, kind) DO UPDATE SET body = EXCLUDED.body,
    draft_source = CASE WHEN EXCLUDED.draft_source = '{}'::jsonb THEN tasks_history.release_documents.draft_source ELSE EXCLUDED.draft_source END,
    updated_by = EXCLUDED.updated_by, updated_at = EXCLUDED.updated_at
WHERE tasks_history.release_documents.workspace_id = @workspace_id
RETURNING id, release_id, kind, body, draft_source::text AS draft_source, updated_by, updated_at;
