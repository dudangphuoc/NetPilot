-- copilot:query GetRepoPoll :one
SELECT r.poll_etag, r.poll_cursor FROM tasks_github.repos r WHERE r.workspace_id = @workspace_id AND r.id = @id;
