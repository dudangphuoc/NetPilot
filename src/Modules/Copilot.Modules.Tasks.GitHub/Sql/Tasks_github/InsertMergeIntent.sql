-- copilot:query InsertMergeIntent :exec
-- A site merge claims the PR before calling GitHub (TASK-26). 0 rows: the PR is merged already or another merge is running; an intent
-- older than @stale_before (its process died mid-call) is taken over.
INSERT INTO tasks_github.merges (id, workspace_id, pr_id, method, merge_sha, head_sha, via, merged_by_user, merged_by_login, merged_at, pending)
VALUES (@id, @workspace_id, @pr_id, @method, NULL, @head_sha, 'site', @merged_by_user, @merged_by_login, @now, true)
ON CONFLICT (workspace_id, pr_id) DO UPDATE SET id = EXCLUDED.id, method = EXCLUDED.method, head_sha = EXCLUDED.head_sha,
    merged_by_user = EXCLUDED.merged_by_user, merged_by_login = EXCLUDED.merged_by_login, merged_at = EXCLUDED.merged_at
WHERE tasks_github.merges.pending AND tasks_github.merges.merged_at < @stale_before;
