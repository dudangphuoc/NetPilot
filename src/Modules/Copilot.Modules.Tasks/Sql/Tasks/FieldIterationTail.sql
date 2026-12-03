-- copilot:query FieldIterationTail :one
SELECT count(*)::int AS count, max(ends_on) AS last_ends_on,
       (array_agg(duration_days ORDER BY ends_on DESC))[1] AS last_duration
FROM tasks.sprints WHERE workspace_id = @workspace_id AND field_id = @field_id;
