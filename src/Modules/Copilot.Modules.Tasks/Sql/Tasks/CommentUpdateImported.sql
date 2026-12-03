-- copilot:query CommentUpdateImported :scalar
-- Jira resync (plan 13 D55): a comment Jira stamped newer than the stored stamp takes the new body; edited_at moves only when the body changed,
-- so the first resync after an import (stamp still null) only records the stamp. Returns 1 when the body changed.
WITH changed AS (
    UPDATE tasks.item_comments
    SET body = @body, external_updated_at = @updated,
        edited_at = CASE WHEN body IS DISTINCT FROM @body THEN @updated ELSE edited_at END
    WHERE workspace_id = @workspace_id AND item_id = @item_id AND source = @source AND external_id = @external_id AND deleted_at IS NULL
      AND (external_updated_at IS NULL OR external_updated_at < @updated)
    RETURNING edited_at IS NOT DISTINCT FROM @updated AS edited)
SELECT count(*)::int FROM changed WHERE edited;
