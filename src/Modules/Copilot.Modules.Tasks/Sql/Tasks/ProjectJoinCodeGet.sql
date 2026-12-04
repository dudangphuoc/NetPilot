-- copilot:query ProjectJoinCodeGet :scalar
-- copilot:no-workspace join code of one project for its owner (plan 13 D8); null while join requests are off.
SELECT join_code FROM tasks.projects WHERE id = @project_id;
