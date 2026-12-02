-- copilot:query AcquireGraphLock :exec
-- Serialises graph writes of one workspace until the transaction ends, so deleting a source's entities never races a merge
-- that links them to another source (NOT EXISTS checks use the statement snapshot).
SELECT pg_advisory_xact_lock(hashtextextended(@workspace_id::text, 0));
