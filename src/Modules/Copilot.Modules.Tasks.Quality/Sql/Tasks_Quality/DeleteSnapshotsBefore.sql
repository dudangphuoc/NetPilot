-- copilot:query DeleteSnapshotsBefore :exec
DELETE FROM tasks_quality.snapshots WHERE workspace_id = @workspace_id AND month < @before_month;
