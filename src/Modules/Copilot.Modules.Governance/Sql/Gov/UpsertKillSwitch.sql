-- copilot:query UpsertKillSwitch :exec
INSERT INTO gov.kill_switches (id, workspace_id, active, reason, set_by, set_at) VALUES (@id, @workspace_id, @active, @reason, @set_by, @now)
ON CONFLICT ((coalesce(workspace_id, '00000000-0000-0000-0000-000000000000'::uuid)))
DO UPDATE SET active = excluded.active, reason = excluded.reason, set_by = excluded.set_by, set_at = excluded.set_at;
