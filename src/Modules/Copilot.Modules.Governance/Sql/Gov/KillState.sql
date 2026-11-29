-- copilot:query KillState :one
SELECT coalesce(bool_or(active) FILTER (WHERE workspace_id = @workspace_id), false) AS workspace,
       coalesce(bool_or(active) FILTER (WHERE workspace_id IS NULL), false) AS instance
FROM gov.kill_switches;
