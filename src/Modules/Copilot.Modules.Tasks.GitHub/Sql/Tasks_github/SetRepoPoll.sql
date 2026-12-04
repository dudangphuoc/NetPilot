-- copilot:query SetRepoPoll :exec
UPDATE tasks_github.repos SET poll_etag = @poll_etag, poll_cursor = @poll_cursor WHERE workspace_id = @workspace_id AND id = @id;
