-- copilot:query ProjectJoinTarget :scalar
-- copilot:no-workspace the open project behind a join code (plan 13 D11).
SELECT id FROM tasks.projects WHERE join_code = @join_code AND closed_at IS NULL;
