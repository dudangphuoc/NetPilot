-- copilot:query ProjectJoinRequestDecide :scalar
-- copilot:no-workspace closes one open request; returns false when someone decided first.
WITH d AS (
    UPDATE tasks.project_join_requests SET decided_at = @now, decided_by = @decided_by, decision = @decision, role = @role
    WHERE id = @id AND decided_at IS NULL
    RETURNING id)
SELECT EXISTS (SELECT 1 FROM d);
