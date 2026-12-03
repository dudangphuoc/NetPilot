-- copilot:query InsertMerge :exec
-- One merge per PR: the first record wins (a site merge stays 'site' when GitHub's webhook for it arrives later).
INSERT INTO tasks_github.merges (id, workspace_id, pr_id, method, merge_sha, head_sha, via, merged_by_user, merged_by_login, merged_at)
VALUES (@id, @workspace_id, @pr_id, @method, @merge_sha, @head_sha, @via, @merged_by_user, @merged_by_login, @merged_at)
ON CONFLICT (workspace_id, pr_id) DO NOTHING;
