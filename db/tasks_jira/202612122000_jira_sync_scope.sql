-- Sync scope of a project's Jira connection. 'selected': only issues pulled by key are tracked; polling re-reads just those
-- (key in (...)) and never imports new issues. 'all': the whole JQL. New binds default to 'selected' (set by the server);
-- existing rows keep 'all' so their behaviour does not change.
ALTER TABLE tasks_jira.connections ADD COLUMN sync_scope text NOT NULL DEFAULT 'all' CHECK (sync_scope IN ('selected', 'all'));
