-- copilot:query UnlinkPr :exec
UPDATE tasks_github.item_prs SET unlinked_at = @now
WHERE workspace_id = @workspace_id AND item_id = @item_id AND pr_id = @pr_id AND unlinked_at IS NULL;
