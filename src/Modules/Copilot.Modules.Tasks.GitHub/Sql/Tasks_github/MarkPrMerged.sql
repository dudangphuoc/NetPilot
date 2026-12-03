-- copilot:query MarkPrMerged :exec
UPDATE tasks_github.pull_requests SET state = 'merged', merged_at = @merged_at, closed_at = coalesce(closed_at, @merged_at), synced_at = @now
WHERE workspace_id = @workspace_id AND id = @id;
