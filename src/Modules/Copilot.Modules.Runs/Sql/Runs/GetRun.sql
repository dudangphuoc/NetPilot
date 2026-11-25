-- copilot:query GetRun :one
-- copilot:no-workspace run id lookup; RunAccess checks workspace permission or ownership
SELECT id, workspace_id, user_id, thread_id, agent, agent_version, status, input_tokens, output_tokens, created_at, updated_at FROM runs.runs WHERE id = @id;
