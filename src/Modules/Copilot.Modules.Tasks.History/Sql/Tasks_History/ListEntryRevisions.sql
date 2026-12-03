-- copilot:query ListEntryRevisions :many
SELECT revision, body, edited_by, edited_at
FROM tasks_history.entry_revisions
WHERE workspace_id = @workspace_id AND entry_id = @entry_id
ORDER BY revision DESC;
