-- copilot:query ListSnapshots :many
-- Newest month first; @person_id null means every person (callers holding tasks.quality.read only).
SELECT s.person_id, s.month, s.metric, s.value, s.sample, s.computed_at
FROM tasks_quality.snapshots s
WHERE s.workspace_id = @workspace_id
  AND (@person_id::uuid IS NULL OR s.person_id = @person_id)
  AND s.month >= @from_month AND s.month <= @to_month
ORDER BY s.month DESC, s.person_id, s.metric
LIMIT @limit;
