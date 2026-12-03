-- copilot:query LinkAuto :many
-- Pairs found from task keys in a PR (arrays of equal length); an existing link, also one a user removed, is left as it is.
INSERT INTO tasks_github.item_prs (workspace_id, item_id, pr_id, linked_by, created_at)
SELECT @workspace_id, t.item_id, t.pr_id, 'auto', @now FROM unnest(@item_ids::uuid[], @pr_ids::uuid[]) AS t(item_id, pr_id)
ON CONFLICT (workspace_id, item_id, pr_id) DO NOTHING
RETURNING item_id, pr_id;
