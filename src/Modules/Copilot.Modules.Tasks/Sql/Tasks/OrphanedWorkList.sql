-- copilot:query OrphanedWorkList :many
-- copilot:no-workspace work left by offboarded accounts @user_ids in projects @project_ids: open items they are assigned, open invites they created, projects they still own (plan 13 D22).
SELECT p.id AS project_id, p.key AS project_key, 'item' AS kind, i.id AS ref_id, i.key || ' ' || i.title AS title, pe.user_id
FROM tasks.items i
JOIN tasks.projects p ON p.workspace_id = i.workspace_id AND p.id = i.project_id
JOIN tasks.people pe ON pe.workspace_id = i.workspace_id AND pe.id = i.assignee_person_id
WHERE p.id = ANY(@project_ids) AND pe.user_id = ANY(@user_ids) AND i.status_category <> 'done' AND i.deleted_remote_at IS NULL AND i.deleted_at IS NULL
UNION ALL
SELECT p.id, p.key, 'invite', v.id, v.name || ' <' || v.email || '>', v.created_by
FROM tasks.project_invites v
JOIN tasks.projects p ON p.id = v.project_id
WHERE p.id = ANY(@project_ids) AND v.created_by = ANY(@user_ids) AND v.accepted_at IS NULL AND v.revoked_at IS NULL AND v.expires_at > @now
UNION ALL
SELECT p.id, p.key, 'owner', p.id, p.name, m.user_id
FROM tasks.project_members m
JOIN tasks.projects p ON p.id = m.project_id
WHERE p.id = ANY(@project_ids) AND m.user_id = ANY(@user_ids) AND m.role = 'owner'
ORDER BY 2, 3, 5
LIMIT 2000;
