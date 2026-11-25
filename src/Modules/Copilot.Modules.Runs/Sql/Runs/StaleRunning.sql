-- copilot:query StaleRunning :many
-- copilot:no-workspace startup sweep over every workspace for runs whose process died
SELECT id FROM runs.runs WHERE status = 'running' AND heartbeat_at < @before;
