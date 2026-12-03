-- D29 (W10b): the board status of a task (tasks.items.status/status_category) is never written by Jira any more. The Jira
-- status is kept on the link, read-only: name, category (todo | in_progress | done) and the Jira "updated" time at which the
-- sync first saw the current value. '' / NULL = not read since this migration; the next pull, webhook or poll fills it.
ALTER TABLE tasks_jira.links ADD COLUMN jira_status text NOT NULL DEFAULT '' CHECK (length(jira_status) <= 60);
ALTER TABLE tasks_jira.links ADD COLUMN jira_status_category text NOT NULL DEFAULT ''
    CHECK (jira_status_category IN ('', 'todo', 'in_progress', 'done'));
ALTER TABLE tasks_jira.links ADD COLUMN jira_status_at timestamptz;
