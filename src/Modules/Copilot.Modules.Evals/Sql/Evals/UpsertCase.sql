-- copilot:query UpsertCase :exec
INSERT INTO evals.cases (id, workspace_id, name, agent, input, criteria, source_message_id, created_at, updated_at)
VALUES (@id, @workspace_id, @name, @agent, @input, @criteria::jsonb, @source_message_id, @now, @now)
ON CONFLICT (id) DO UPDATE SET name = EXCLUDED.name, agent = EXCLUDED.agent, input = EXCLUDED.input, criteria = EXCLUDED.criteria,
    updated_at = EXCLUDED.updated_at
WHERE evals.cases.workspace_id = EXCLUDED.workspace_id AND evals.cases.deleted_at IS NULL;
