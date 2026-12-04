-- copilot:query ProjectUnpublish :exec
-- copilot:no-workspace a deleted project leaves the public directory and every public page at once.
UPDATE tasks.projects SET published_at = NULL, public_slug = NULL WHERE id = @project_id;
