-- copilot:query SourceCounts :one
-- Totals per scope for the tabs (one index scan, no rows shipped).
SELECT count(*) FILTER (WHERE owner_user_id IS NULL AND thread_id IS NULL AND NOT instance_wide)::int AS workspace,
       count(*) FILTER (WHERE owner_user_id IS NOT NULL AND thread_id IS NULL)::int AS private,
       count(*) FILTER (WHERE thread_id IS NOT NULL)::int AS threads,
       count(*) FILTER (WHERE instance_wide)::int AS instance,
       coalesce(sum(chunks) FILTER (WHERE thread_id IS NULL), 0)::int AS chunks
FROM knowledge.sources WHERE workspace_id = @workspace_id AND deleted_at IS NULL;
