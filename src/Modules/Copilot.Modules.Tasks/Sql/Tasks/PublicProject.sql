-- copilot:query PublicProject :one
-- copilot:no-workspace anonymous read by slug (plan 13 D25, D26); an unknown slug and an unpublished project both return no row.
SELECT p.key, p.name, p.short_description, p.readme
FROM tasks.projects p
WHERE p.public_slug = @slug AND p.published_at IS NOT NULL;
