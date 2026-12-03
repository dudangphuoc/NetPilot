-- copilot:query OffboardedPeopleSeen :many
-- copilot:no-workspace which of @user_ids appear as a task person in a project @caller is a member of (every project when @all); names stay on history (plan 13 D19).
SELECT DISTINCT pe.user_id
FROM tasks.people pe
JOIN tasks.projects p ON p.workspace_id = pe.workspace_id
WHERE pe.user_id = ANY(@user_ids)
  AND (@all OR EXISTS (SELECT 1 FROM tasks.project_members m WHERE m.project_id = p.id AND m.user_id = @caller));
