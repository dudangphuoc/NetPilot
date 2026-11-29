-- copilot:query LastStep :one
-- The last model call of a run (auto-compaction check).
SELECT coalesce((payload->>'input_tokens')::bigint, 0) AS input_tokens, coalesce((payload->>'output_tokens')::bigint, 0) AS output_tokens,
       coalesce(payload->>'model', '') AS model
FROM runs.events WHERE run_id = @run_id AND type = 'StepFinished' ORDER BY seq DESC LIMIT 1;
