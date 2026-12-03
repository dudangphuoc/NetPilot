-- copilot:query MarkWorklogSkipped :exec
-- The target system refused the worklog for good; @push_error is '<system> <status>: <detail>'.
UPDATE tasks.item_worklogs SET push_error = left(@push_error, 400)
WHERE workspace_id = @workspace_id AND id = @id AND source = 'copilot' AND external_id IS NULL;
