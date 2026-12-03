-- copilot:query CompleteMerge :exec
-- GitHub accepted the site merge. 0 rows: the webhook finished the intent first (and wrote the timeline); FillMergeSha then keeps the sha.
UPDATE tasks_github.merges SET pending = false, merge_sha = @merge_sha, merged_at = @merged_at
WHERE workspace_id = @workspace_id AND id = @id AND pending;
