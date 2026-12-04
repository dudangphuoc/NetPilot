-- copilot:query WorkflowStatusCounts :many
SELECT lower(status) AS status, count(*)::int AS count
FROM tasks.items WHERE workspace_id = @workspace_id AND project_id = @project_id AND deleted_at IS NULL
GROUP BY lower(status);
