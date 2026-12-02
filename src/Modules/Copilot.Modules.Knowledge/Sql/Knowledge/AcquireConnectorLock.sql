-- copilot:query AcquireConnectorLock :exec
-- copilot:no-workspace one instance-wide lock serialises connector claims so the per-workspace cap holds across workers and nodes
-- Two-int key space (1262, 2); (1262, 1) is the source claim lock.
SELECT pg_advisory_xact_lock(1262, 2);
