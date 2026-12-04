-- copilot:query SprintReportSprints :many
SELECT id, name, starts_on, ends_on, state, goal
FROM tasks.sprints
WHERE workspace_id = @workspace_id AND project_id = @project_id
ORDER BY starts_on, id;
