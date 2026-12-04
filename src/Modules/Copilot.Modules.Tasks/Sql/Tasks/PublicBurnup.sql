-- copilot:query PublicBurnup :many
-- Burn-up of a published project, one row per UTC day (same rule as InsightBurnup).
SELECT g.day::date AS day,
       count(i.id)::int AS scope,
       count(i.id) FILTER (WHERE COALESCE(e.category, i.status_category) = 'done')::int AS done
FROM tasks.projects p
CROSS JOIN generate_series(@from_day::date, @to_day::date, interval '1 day') AS g(day)
CROSS JOIN LATERAL (SELECT (g.day::date + 1)::timestamp AT TIME ZONE 'UTC' AS day_end) b
LEFT JOIN tasks.items i
       ON i.workspace_id = p.workspace_id AND i.project_id = p.id AND i.deleted_remote_at IS NULL AND i.deleted_at IS NULL AND i.created_at < b.day_end
LEFT JOIN LATERAL (
    SELECT ev.new #>> '{}' AS category
    FROM tasks.item_events ev
    WHERE ev.workspace_id = i.workspace_id AND ev.item_id = i.id AND ev.field = 'status_category' AND ev.at < b.day_end
    ORDER BY ev.at DESC, ev.id DESC
    LIMIT 1) e ON true
WHERE p.public_slug = @slug AND p.published_at IS NOT NULL
GROUP BY g.day
ORDER BY g.day;
