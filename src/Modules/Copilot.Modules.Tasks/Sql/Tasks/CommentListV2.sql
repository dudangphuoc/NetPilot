-- copilot:query CommentListV2 :many
-- Comments with edit/delete state (plan 13 D54); a deleted comment keeps its row and loses its body.
SELECT c.id, c.item_id, c.author_person_id, c.author_user_id, p.display_name AS author_name, CASE WHEN c.deleted_at IS NULL THEN c.body ELSE '' END AS body,
       c.source, c.external_id, c.at, c.push_error, c.edited_at, c.deleted_at IS NOT NULL AS deleted
FROM tasks.item_comments c
LEFT JOIN tasks.people p ON p.workspace_id = c.workspace_id AND p.id = c.author_person_id
WHERE c.workspace_id = @workspace_id AND c.item_id = @item_id
ORDER BY c.at, c.id
LIMIT @limit;
