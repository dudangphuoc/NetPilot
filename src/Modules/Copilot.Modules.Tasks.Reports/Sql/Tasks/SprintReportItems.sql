-- copilot:query SprintReportItems :many
SELECT i.id, i.key, i.title, i.status, i.status_category, i.labels, i.story_points, i.estimate_seconds,
       coalesce(p.display_name, '') AS assignee, coalesce(n.note, '') AS release_note
FROM tasks.items i
LEFT JOIN tasks.people p ON p.workspace_id = i.workspace_id AND p.id = i.assignee_person_id
LEFT JOIN tasks.item_release_notes n ON n.workspace_id = i.workspace_id AND n.item_id = i.id
WHERE i.workspace_id = @workspace_id AND i.sprint_id = @sprint_id AND i.deleted_remote_at IS NULL AND i.deleted_at IS NULL
ORDER BY i.key
LIMIT 2000;
