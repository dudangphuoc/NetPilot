-- copilot:query PublicPublishSettings :one
-- copilot:no-workspace publish state of one project for its admins (plan 13 D24); callers check the role.
SELECT p.published_at, p.public_slug AS slug, p.public_show_comments AS show_comments
FROM tasks.projects p
WHERE p.id = @project_id;
