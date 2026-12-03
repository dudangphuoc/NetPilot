-- copilot:query EnsureSchedules :exec
-- copilot:no-workspace background worker: one schedule row per workspace whose quality policy is on, due at once when new.
INSERT INTO tasks_quality.schedules (workspace_id, next_run_at)
SELECT w, @now FROM unnest(@workspace_ids::uuid[]) AS w
ON CONFLICT (workspace_id) DO NOTHING;
