-- copilot:query HandoverOpenItems :many
-- Open items of one project assigned to the person that holds @user_id; done and remotely deleted items keep their assignee (history, plan 13 D19).
SELECT i.id
FROM tasks.items i
JOIN tasks.people pe ON pe.workspace_id = i.workspace_id AND pe.id = i.assignee_person_id
WHERE i.workspace_id = @workspace_id AND i.project_id = @project_id AND pe.user_id = @user_id
  AND i.status_category <> 'done' AND i.deleted_remote_at IS NULL AND i.deleted_at IS NULL
ORDER BY i.id
LIMIT 5000;
