-- copilot:query ProjectSyncStateJira :one
-- State of the project's Jira connection for "Sync now" (plan 13 D56): requested/locked flags and the latest run.
SELECT c.run_requested_at IS NOT NULL AS requested,
       coalesce(c.locked_at >= @now - interval '10 minutes', false) AS locked,
       r.status, r.started_at, r.finished_at, coalesce(r.error, '') AS error, coalesce(r.created + r.updated, 0) AS count
FROM tasks_jira.connections c
LEFT JOIN LATERAL (SELECT s.status, s.started_at, s.finished_at, s.error, s.created, s.updated
                   FROM tasks_jira.sync_runs s
                   WHERE s.workspace_id = c.workspace_id AND s.connection_id = c.id
                   ORDER BY s.started_at DESC, s.id DESC LIMIT 1) r ON true
WHERE c.workspace_id = @workspace_id
ORDER BY c.created_at, c.id
LIMIT 1;
