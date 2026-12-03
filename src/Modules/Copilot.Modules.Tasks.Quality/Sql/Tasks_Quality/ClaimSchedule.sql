-- copilot:query ClaimSchedule :scalar
-- copilot:no-workspace background worker: one due workspace among those with the policy on, lease free or older than 30 minutes (D10).
UPDATE tasks_quality.schedules SET locked_at = @now, lease_id = @lease
WHERE workspace_id = (SELECT s.workspace_id FROM tasks_quality.schedules s
                      WHERE s.workspace_id = ANY(@workspace_ids::uuid[]) AND s.next_run_at <= @now
                        AND (s.locked_at IS NULL OR s.locked_at < @now - interval '30 minutes')
                      ORDER BY s.next_run_at, s.workspace_id FOR UPDATE SKIP LOCKED LIMIT 1)
RETURNING workspace_id;
