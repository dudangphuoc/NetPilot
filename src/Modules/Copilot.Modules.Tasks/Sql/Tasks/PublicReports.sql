-- copilot:query PublicReports :many
-- copilot:no-workspace published report snapshots of a published project (plan 13 D26, W3 published_at).
SELECT s.id, s.layout_key, s.period_start, s.period_end, s.published_at
FROM tasks.projects p
JOIN tasks.report_snapshots s ON s.project_id = p.id
WHERE p.public_slug = @slug AND p.published_at IS NOT NULL AND s.published_at IS NOT NULL
ORDER BY s.period_end DESC, s.created_at DESC
LIMIT 200;
