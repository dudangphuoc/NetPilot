-- copilot:query ProjectGetMemberRole :scalar
-- copilot:no-workspace role of one user in one project.
SELECT role FROM tasks.project_members WHERE project_id = @project_id AND user_id = @user_id;
