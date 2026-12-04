-- copilot:query ProjectKnowledgeItems :many
-- Items of one project changed after the (@since, @since_id) mark, by the later of the item update and its last comment.
SELECT x.id, x.key, x.title, x.description, x.status, x.deleted, x.stamp
FROM (
    SELECT i.id, i.key, i.title, i.description, i.status, (i.deleted_remote_at IS NOT NULL OR i.deleted_at IS NOT NULL) AS deleted,
           GREATEST(i.updated_at, COALESCE((SELECT max(c.at) FROM tasks.item_comments c
                                            WHERE c.workspace_id = i.workspace_id AND c.item_id = i.id), i.updated_at)) AS stamp
    FROM tasks.items i
    WHERE i.workspace_id = @workspace_id AND i.project_id = @project_id
) x
WHERE (x.stamp, x.id) > (@since::timestamptz, @since_id::uuid)
ORDER BY x.stamp, x.id
LIMIT @limit;
