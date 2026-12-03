-- copilot:query ProjectDeleteMember :exec
-- copilot:no-workspace removes one membership.
DELETE FROM tasks.project_members WHERE project_id = @project_id AND user_id = @user_id;
