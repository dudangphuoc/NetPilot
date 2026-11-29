-- copilot:query LoadCheckpoint :scalar
-- copilot:no-workspace run id lookup by the harness; API access is checked by RunAccess
SELECT checkpoint::text FROM runs.runs WHERE id = @id;
