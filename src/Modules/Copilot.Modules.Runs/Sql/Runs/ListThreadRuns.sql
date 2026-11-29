-- copilot:query ListThreadRuns :many
-- copilot:no-workspace runs of one thread; GetSession checks access on the run it was opened from
SELECT r.id, r.workspace_id, r.user_id, r.thread_id, r.agent, r.agent_version, r.status, r.input_tokens, r.output_tokens, r.created_at, r.updated_at,
       r.environment, coalesce(t.title, '') AS title,
       left(coalesce(m.text, jsonb_path_query_first(r.checkpoint, '$.messages[*] ? (@.role == "user").contents[0].text') #>> '{}', ''), 300) AS question,
       coalesce(s.model, r.checkpoint->>'model', '') AS model, coalesce(f.message, '') AS error, r.cost_micros
FROM runs.runs r
LEFT JOIN runs.thread_runs tr ON tr.run_id = r.id
LEFT JOIN runs.threads t ON t.id = tr.thread_id
LEFT JOIN runs.messages m ON m.id = tr.user_message_id
LEFT JOIN LATERAL (SELECT e.payload->>'model' AS model FROM runs.events e WHERE e.run_id = r.id AND e.type = 'StepFinished' ORDER BY e.seq DESC LIMIT 1) s ON true
LEFT JOIN LATERAL (SELECT e.payload->>'message' AS message FROM runs.events e WHERE e.run_id = r.id AND e.type = 'RunFailed' ORDER BY e.seq DESC LIMIT 1) f ON true
WHERE tr.thread_id = @thread_id
ORDER BY r.created_at;
