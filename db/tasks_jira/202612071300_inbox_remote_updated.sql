-- TASK-31: the signed webhook payload carries issue.fields.updated. The worker compares it with links.jira_updated before
-- re-reading the issue and drops events that are not newer, so echoes of Copilot's own pushes cost no GET. NULL = unknown
-- (payload without the field, or rows collapsed from such an event): the worker re-reads as before.
ALTER TABLE tasks_jira.inbox ADD COLUMN remote_updated timestamptz;
