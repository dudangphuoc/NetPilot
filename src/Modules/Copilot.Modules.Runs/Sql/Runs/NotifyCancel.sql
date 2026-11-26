-- copilot:query NotifyCancel :exec
-- Asks the node that executes the run to stop it (LISTEN copilot_run_cancel, FIX-13); delivered on commit.
SELECT pg_notify('copilot_run_cancel', @run_id);
