-- copilot:query SnapshotSetPublished :exec
UPDATE tasks.report_snapshots
SET published_at = CASE WHEN @published THEN coalesce(published_at, @now) END
WHERE id = @id;
