-- copilot:query SnapshotInsert :exec
INSERT INTO tasks.report_snapshots (id, project_id, owner_user_id, layout_key, period_start, period_end, data, created_at)
VALUES (@id, @project_id::uuid, @owner_user_id::uuid, @layout_key, @period_start, @period_end, @data::jsonb, @now);
