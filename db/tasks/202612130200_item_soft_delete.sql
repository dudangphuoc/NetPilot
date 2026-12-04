-- Soft delete of tasks (DeleteTaskItems, Jira out-of-scope cleanup). A set deleted_at hides the task from lists, boards, public pages,
-- reports and search; GetItem/LockItem treat it as missing. The key stays taken. Jira links of deleted tasks are no longer tracked.
ALTER TABLE tasks.items ADD COLUMN deleted_at timestamptz;
