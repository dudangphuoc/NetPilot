-- copilot:query PublicFile :scalar
-- copilot:no-workspace anonymous read by slug (plan 13 D53): the workspace of a published project when @file_id is a live attachment of one of its
-- items. A file referenced only from comments is public only while the project shows comments.
SELECT p.workspace_id
FROM tasks.projects p
JOIN tasks.items i ON i.workspace_id = p.workspace_id AND i.project_id = p.id AND i.deleted_remote_at IS NULL AND i.deleted_at IS NULL
JOIN tasks.item_attachments a ON a.workspace_id = i.workspace_id AND a.item_id = i.id AND a.file_id = @file_id AND a.deleted_at IS NULL
WHERE p.public_slug = @slug AND p.published_at IS NOT NULL
  AND (p.public_show_comments OR strpos(i.description, '/files/' || @file_id::text) > 0
       OR NOT EXISTS (SELECT 1 FROM tasks.item_comments c WHERE c.workspace_id = i.workspace_id AND c.item_id = i.id AND c.deleted_at IS NULL
                      AND strpos(c.body, '/files/' || @file_id::text) > 0))
LIMIT 1;
