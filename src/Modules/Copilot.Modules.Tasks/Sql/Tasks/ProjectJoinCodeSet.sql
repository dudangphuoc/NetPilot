-- copilot:query ProjectJoinCodeSet :exec
-- copilot:no-workspace sets or clears the join code of one project (plan 13 D8); null stops join requests.
UPDATE tasks.projects SET join_code = @join_code WHERE id = @project_id;
