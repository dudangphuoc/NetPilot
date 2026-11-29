-- copilot:query UpsertMember :exec
INSERT INTO iam.members (workspace_id, user_id, role, created_at) VALUES (@workspace_id, @user_id, @role, @now)
ON CONFLICT (workspace_id, user_id) DO UPDATE SET role = EXCLUDED.role;
