-- copilot:query ListHistoryPeople :many
-- Display names of the authors of one timeline document.
SELECT p.id, p.display_name
FROM tasks.people p
WHERE p.workspace_id = @workspace_id AND p.id = ANY(@ids::uuid[]);
