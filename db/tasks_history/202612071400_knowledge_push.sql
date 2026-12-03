-- TASK-37 (C-59): the timeline is pushed into Knowledge as one Markdown document per (project, UTC month) through the
-- workspace push connector named tasks-history. knowledge_revision = the entry revision last included in that document;
-- NULL (read as 0) or different from revision = still to push. Entries written before this migration start pending, so the first push
-- after an admin creates the connector backfills the whole timeline.
ALTER TABLE tasks_history.entries ADD COLUMN knowledge_revision integer;
CREATE INDEX entries_knowledge_pending ON tasks_history.entries (workspace_id, at)
    WHERE COALESCE(knowledge_revision, 0) <> revision;
