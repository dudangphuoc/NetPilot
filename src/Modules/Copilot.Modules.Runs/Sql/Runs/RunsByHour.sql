-- copilot:query RunsByHour :many
-- copilot:no-workspace instance-wide run counts per hour for the public status sparkline
SELECT date_trunc('hour', created_at) AS hour, count(*)::int AS runs
FROM runs.runs WHERE created_at >= @since GROUP BY 1 ORDER BY 1;
