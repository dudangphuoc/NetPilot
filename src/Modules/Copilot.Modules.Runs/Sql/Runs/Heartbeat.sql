-- copilot:query Heartbeat :exec
-- copilot:no-workspace liveness of a run being executed by this process
UPDATE runs.runs SET heartbeat_at = @now WHERE id = @id;
