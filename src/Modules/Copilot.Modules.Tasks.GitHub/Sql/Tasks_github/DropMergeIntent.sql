-- copilot:query DropMergeIntent :exec
-- GitHub refused or the call failed: the PR is free for the next attempt.
DELETE FROM tasks_github.merges WHERE workspace_id = @workspace_id AND id = @id AND pending;
