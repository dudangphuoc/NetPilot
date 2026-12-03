-- copilot:query LinkManual :scalar
-- Returns true when the link is new or was removed before (a timeline entry is due).
INSERT INTO tasks_github.item_prs (workspace_id, item_id, pr_id, linked_by, linked_by_user, created_at)
VALUES (@workspace_id, @item_id, @pr_id, 'manual', @user_id, @now)
ON CONFLICT (workspace_id, item_id, pr_id) DO UPDATE SET linked_by = 'manual', linked_by_user = EXCLUDED.linked_by_user, unlinked_at = NULL
    WHERE tasks_github.item_prs.unlinked_at IS NOT NULL
RETURNING true;
