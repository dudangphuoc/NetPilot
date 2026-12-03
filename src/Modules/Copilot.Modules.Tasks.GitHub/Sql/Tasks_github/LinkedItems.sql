-- copilot:query LinkedItems :many
SELECT item_id, pr_id FROM tasks_github.item_prs WHERE workspace_id = @workspace_id AND pr_id = ANY(@pr_ids) AND unlinked_at IS NULL;
