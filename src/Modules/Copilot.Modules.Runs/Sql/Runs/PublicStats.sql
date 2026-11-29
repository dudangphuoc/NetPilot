-- copilot:query PublicStats :one
-- copilot:no-workspace instance-wide aggregates for the public status (landing page): counts only, no ids or content
SELECT
  (SELECT count(*) FROM runs.runs WHERE created_at >= @since) AS runs,
  (SELECT count(*) FROM runs.events WHERE type = 'ToolCallStarted' AND at >= @since) AS tool_calls,
  (SELECT count(DISTINCT user_id) FROM runs.runs WHERE created_at >= @since) AS active_users,
  (SELECT count(*) FROM runs.runs WHERE created_at >= @since AND agent LIKE 'mcp:%') AS mcp_sessions,
  coalesce((SELECT (percentile_cont(0.5) WITHIN GROUP (ORDER BY extract(epoch FROM updated_at - created_at) * 1000))::bigint
            FROM runs.runs WHERE created_at >= @since AND status = 'completed' AND agent NOT LIKE 'mcp:%'), 0) AS median_run_ms;
