-- copilot:query GlobalRequestRun :scalar
-- copilot:no-workspace "Sync now" on a global connection: every enabled project connection pointing at it is requested once (same path as RunJiraImport).
WITH requested AS (
    UPDATE tasks_jira.connections SET run_requested_at = @now WHERE global_connection_id = @id AND enabled RETURNING 1)
SELECT count(*)::int FROM requested;
