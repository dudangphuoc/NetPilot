-- copilot:query GetHistoryProjectKey :scalar
-- Key of one project of the workspace; names the folder of its timeline documents in Knowledge.
SELECT p.key FROM tasks.projects p WHERE p.workspace_id = @workspace_id AND p.id = @id;
