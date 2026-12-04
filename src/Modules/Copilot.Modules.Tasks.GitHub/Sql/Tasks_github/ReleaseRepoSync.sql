-- copilot:query ReleaseRepoSync :exec
-- Only the worker holding @lease frees the repo. The next poll is due after poll_minutes of the bound global connection
-- (@default_minutes when the workspace is not bound).
UPDATE tasks_github.repos SET locked_at = NULL, lease_id = NULL,
    next_sync_at = @now + make_interval(mins => coalesce((SELECT g.poll_minutes FROM tasks_github.project_bindings b
        JOIN tasks_github.global_connections g ON g.id = b.global_connection_id WHERE b.workspace_id = @workspace_id), @default_minutes::int))
WHERE workspace_id = @workspace_id AND id = @id AND lease_id = @lease;
