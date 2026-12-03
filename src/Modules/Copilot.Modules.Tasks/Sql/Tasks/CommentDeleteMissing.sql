-- copilot:query CommentDeleteMissing :scalar
-- Jira resync (plan 13 D55): comments of @source no longer in the complete list Jira returned are soft-deleted. Returns the number deleted.
WITH gone AS (
    UPDATE tasks.item_comments SET deleted_at = @now
    WHERE workspace_id = @workspace_id AND item_id = @item_id AND source = @source AND deleted_at IS NULL
      AND NOT (external_id = ANY (@keep::text[]))
    RETURNING 1)
SELECT count(*)::int FROM gone;
