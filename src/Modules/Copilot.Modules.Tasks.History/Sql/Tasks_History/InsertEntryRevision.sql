-- copilot:query InsertEntryRevision :exec
-- Keeps the body as it was at @revision, before the edit that replaces it.
INSERT INTO tasks_history.entry_revisions (id, workspace_id, entry_id, revision, body, edited_by, edited_at)
VALUES (@id, @workspace_id, @entry_id, @revision, @body, @edited_by, @edited_at);
