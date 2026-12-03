-- copilot:query ProjectUpsertMember :exec
-- copilot:no-workspace project membership is per user (D4); the hidden workspace copy is written by ProjectSyncWorkspaceMember.
INSERT INTO tasks.project_members (project_id, user_id, role, added_by, added_at) VALUES (@project_id, @user_id, @role, @added_by, @now)
ON CONFLICT (project_id, user_id) DO UPDATE SET role = EXCLUDED.role;
