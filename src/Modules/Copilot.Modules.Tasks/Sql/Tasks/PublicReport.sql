-- copilot:query PublicReport :one
-- copilot:no-workspace one published snapshot of a published project, with its data for the PDF.
SELECT s.layout_key, s.period_start, s.period_end, s.data::text AS data, p.name AS project_name
FROM tasks.projects p
JOIN tasks.report_snapshots s ON s.project_id = p.id
WHERE p.public_slug = @slug AND p.published_at IS NOT NULL AND s.published_at IS NOT NULL AND s.id = @id;
