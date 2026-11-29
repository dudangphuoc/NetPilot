-- copilot:query RunUsage :many
-- A workspace's runs per day, agent and user since a date (Admin Dashboard S-16); @user_id limits it to one person.
SELECT date_trunc('day', created_at) AS day, agent, user_id, count(*)::int AS runs, count(*) FILTER (WHERE status = 'failed')::int AS failed,
       sum(input_tokens)::bigint AS input_tokens, sum(output_tokens)::bigint AS output_tokens, sum(cost_micros)::bigint AS cost_micros
FROM runs.runs WHERE workspace_id = @workspace_id AND created_at >= @since AND (@user_id::uuid IS NULL OR user_id = @user_id)
GROUP BY 1, 2, 3 ORDER BY 1 DESC, 6 DESC;
