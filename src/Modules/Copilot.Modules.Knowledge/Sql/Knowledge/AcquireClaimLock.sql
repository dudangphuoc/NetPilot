-- copilot:query AcquireClaimLock :exec
-- copilot:no-workspace one instance-wide lock serialises source claims so the per-workspace cap holds across workers and nodes
-- Two-int key space (1262, 1), separate from the one-bigint graph locks.
SELECT pg_advisory_xact_lock(1262, 1);
