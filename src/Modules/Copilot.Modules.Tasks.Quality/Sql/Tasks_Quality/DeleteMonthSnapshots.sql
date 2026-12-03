-- copilot:query DeleteMonthSnapshots :exec
-- A recompute replaces the whole month, so people who no longer have a sample lose their old rows.
DELETE FROM tasks_quality.snapshots WHERE workspace_id = @workspace_id AND month = @month;
