-- copilot:query ThreadRunStats :many
-- copilot:no-workspace by thread; the handler checks the thread is the caller's own (ThreadAccess)
-- Every run of a thread: totals, model calls, tool calls and the last call (tokens, model, request characters by part)
-- from its StepFinished events (Chatbox usage per turn and context view, C-32).
SELECT r.id AS run_id, r.status, r.input_tokens, r.output_tokens, coalesce(s.calls, 0)::int AS calls,
       coalesce(s.duration_ms, 0)::bigint AS duration_ms, coalesce(t.tools, 0)::int AS tool_calls,
       coalesce(l.payload->>'model', '') AS model,
       coalesce((l.payload->>'input_tokens')::bigint, 0) AS last_input_tokens,
       coalesce((l.payload->>'output_tokens')::bigint, 0) AS last_output_tokens,
       coalesce((l.payload->>'system_chars')::bigint, 0) AS system_chars,
       coalesce((l.payload->>'summary_chars')::bigint, 0) AS summary_chars,
       coalesce((l.payload->>'tool_chars')::bigint, 0) AS tool_chars,
       coalesce((l.payload->>'message_chars')::bigint, 0) AS message_chars,
       r.created_at, r.updated_at, r.cost_micros
FROM runs.thread_runs tr
JOIN runs.runs r ON r.id = tr.run_id
LEFT JOIN LATERAL (SELECT count(*) AS calls, sum((e.payload->>'duration_ms')::bigint) AS duration_ms
                   FROM runs.events e WHERE e.run_id = r.id AND e.type = 'StepFinished') s ON true
LEFT JOIN LATERAL (SELECT e.payload FROM runs.events e WHERE e.run_id = r.id AND e.type = 'StepFinished' ORDER BY e.seq DESC LIMIT 1) l ON true
LEFT JOIN LATERAL (SELECT count(*) AS tools FROM runs.events e WHERE e.run_id = r.id AND e.type = 'ToolCallStarted') t ON true
WHERE tr.thread_id = @thread_id
ORDER BY r.created_at;
