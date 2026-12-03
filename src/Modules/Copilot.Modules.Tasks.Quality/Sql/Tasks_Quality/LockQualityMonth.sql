-- copilot:query LockQualityMonth :exec
-- Serialises recomputes of one (workspace, month) until the transaction ends, so a manual recompute racing the worker
-- waits instead of inserting the same primary keys twice (TASK-35).
SELECT pg_advisory_xact_lock(hashtextextended('tasks_quality:' || @workspace_id::text || ':' || @month::text, 0));
