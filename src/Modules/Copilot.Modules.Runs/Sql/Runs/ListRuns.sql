-- copilot:query ListRuns :many
-- A workspace's runs, or (no workspace) the caller's personal runs, with what a person reads in a list: the thread
-- title, the question, the environment, the answering model and the error of a failed run. Scope (C-42): all | dev (dev
-- runs + own) | own.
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
WHERE (r.workspace_id = @workspace_id OR (@workspace_id::uuid IS NULL AND r.workspace_id IS NULL AND r.user_id = @user_id))
  AND (@status::text IS NULL OR r.status = @status)
  AND (@scope::text = 'all' OR r.user_id = @user_id OR (@scope = 'dev' AND r.environment = 'dev'))
ORDER BY r.created_at DESC LIMIT @limit;
