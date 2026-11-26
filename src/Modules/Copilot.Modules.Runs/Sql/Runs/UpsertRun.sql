-- copilot:query UpsertRun :exec
INSERT INTO runs.runs (id, workspace_id, user_id, thread_id, agent, agent_version, status, checkpoint, input_tokens, output_tokens, cost_micros, environment, created_at, updated_at, heartbeat_at)
VALUES (@id, @workspace_id, @user_id, @thread_id, @agent, @agent_version, @status, @checkpoint::jsonb, @input_tokens, @output_tokens, @cost_micros, @environment, @now, @now, @now)
ON CONFLICT (id) DO UPDATE SET agent_version = excluded.agent_version, status = excluded.status, checkpoint = excluded.checkpoint,
    input_tokens = excluded.input_tokens, output_tokens = excluded.output_tokens, cost_micros = excluded.cost_micros, updated_at = excluded.updated_at, heartbeat_at = excluded.heartbeat_at;
