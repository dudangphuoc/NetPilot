-- copilot:query TokensSince :scalar
-- Tokens a workspace's runs of one environment used since a time (daily budget, C-33).
SELECT coalesce(sum(input_tokens + output_tokens), 0)::bigint FROM runs.runs
WHERE workspace_id = @workspace_id AND environment = @environment AND created_at >= @since;
