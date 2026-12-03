-- copilot:query ProjectKnowledgeComments :many
-- Comments of the given items with the author name, oldest first: the comment part of each item knowledge document.
SELECT c.item_id, COALESCE(p.display_name, '') AS author, c.body, c.at
FROM tasks.item_comments c
LEFT JOIN tasks.people p ON p.workspace_id = c.workspace_id AND p.id = c.author_person_id
WHERE c.workspace_id = @workspace_id AND c.item_id = ANY(@item_ids::uuid[])
ORDER BY c.item_id, c.at, c.id
LIMIT 20000;
