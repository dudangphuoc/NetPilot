-- copilot:query WorkspaceAdminCheck :scalar
-- copilot:no-workspace Tools does not reference Tasks: the role of the user in the project that owns the workspace; NULL when not a member.
SELECT m.role FROM tasks.projects p JOIN tasks.project_members m ON m.project_id = p.id AND m.user_id = @user_id
WHERE p.workspace_id = @workspace_id;
