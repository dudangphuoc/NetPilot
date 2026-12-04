-- copilot:query ListPendingComments :many
-- Copilot comments of the item not yet pushed to any system and not refused for good (push_error), oldest first.
SELECT c.id, c.item_id, c.author_person_id, p.display_name AS author_name, c.body, c.source, c.external_id, c.at, c.push_error
FROM tasks.item_comments c
LEFT JOIN tasks.people p ON p.workspace_id = c.workspace_id AND p.id = c.author_person_id
WHERE c.workspace_id = @workspace_id AND c.item_id = @item_id AND c.source = 'copilot' AND c.external_id IS NULL AND c.push_error IS NULL AND c.deleted_at IS NULL
ORDER BY c.at, c.id
LIMIT 50;
