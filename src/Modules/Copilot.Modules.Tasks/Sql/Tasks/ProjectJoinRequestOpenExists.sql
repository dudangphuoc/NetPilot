-- copilot:query ProjectJoinRequestOpenExists :scalar
-- copilot:no-workspace whether the user already waits for a decision on this project.
SELECT EXISTS (SELECT 1 FROM tasks.project_join_requests WHERE project_id = @project_id AND user_id = @user_id AND decided_at IS NULL);
