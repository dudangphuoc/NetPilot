-- copilot:query MoveState :one
-- Whether sources of the workspace are being processed and how many chunks its moved sources hold.
SELECT count(*) FILTER (WHERE status IN ('processing', 'queued'))::int AS pending,
       coalesce(sum(chunks) FILTER (WHERE status = 'ready'), 0)::bigint AS chunks
FROM knowledge.sources WHERE workspace_id = @workspace_id AND deleted_at IS NULL AND NOT instance_wide;
