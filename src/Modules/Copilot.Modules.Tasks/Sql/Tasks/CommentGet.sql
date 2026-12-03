-- copilot:query CommentGet :one
SELECT id, item_id, author_person_id, author_user_id, body, source, external_id, at, edited_at, deleted_at
FROM tasks.item_comments
WHERE workspace_id = @workspace_id AND id = @id;
