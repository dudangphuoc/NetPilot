-- copilot:query ListCases :many
SELECT id, name, agent, input, criteria::text AS criteria, source_message_id, updated_at, suite, history::text AS history FROM evals.cases
WHERE workspace_id = @workspace_id AND deleted_at IS NULL ORDER BY created_at;
