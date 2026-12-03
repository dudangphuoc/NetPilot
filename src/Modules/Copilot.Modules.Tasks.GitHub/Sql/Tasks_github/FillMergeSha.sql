-- copilot:query FillMergeSha :exec
-- The webhook finished the site intent before the merge call returned (TASK-46): only the site's own record (via 'site', same intent id)
-- takes the merge commit, and only while GitHub's event left it empty.
UPDATE tasks_github.merges SET merge_sha = @merge_sha
WHERE workspace_id = @workspace_id AND id = @id AND NOT pending AND via = 'site' AND merge_sha IS NULL;
