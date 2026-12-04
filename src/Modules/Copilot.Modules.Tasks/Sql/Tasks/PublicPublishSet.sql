-- copilot:query PublicPublishSet :one
-- copilot:no-workspace publish or unpublish one project (plan 13 D24); a published project keeps its slug, unpublishing clears it.
UPDATE tasks.projects
SET public_slug = CASE WHEN @enabled::boolean THEN COALESCE(public_slug, @slug::text) END,
    published_at = CASE WHEN @enabled::boolean THEN COALESCE(published_at, @now::timestamptz) END,
    public_show_comments = @show_comments
WHERE id = @project_id
RETURNING published_at, public_slug AS slug, public_show_comments AS show_comments;
