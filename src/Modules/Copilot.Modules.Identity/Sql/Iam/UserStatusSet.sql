-- copilot:query UserStatusSet :exec
-- copilot:no-workspace instance admins only: moves an account between pending, active and offboarded and records who did it
UPDATE iam.users SET status = @status, status_changed_at = @now, status_changed_by = @changed_by WHERE id = @id;
