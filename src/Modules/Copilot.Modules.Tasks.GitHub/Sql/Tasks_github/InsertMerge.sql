-- copilot:query InsertMerge :one
-- GitHub reported the merge (webhook or sync). One merge per PR: a finished record wins and nothing is returned. A pending site intent
-- for the same head merged by the intent holder's GitHub login is finished as 'site' (the site call merged it but its own commit has not
-- landed, TASK-26); an intent for another head or merged by someone else on GitHub is replaced by GitHub's record (TASK-42). The returned
-- row tells the caller which merge to write to the timeline.
INSERT INTO tasks_github.merges AS m (id, workspace_id, pr_id, method, merge_sha, head_sha, via, merged_by_user, merged_by_login, merged_at)
VALUES (@id, @workspace_id, @pr_id, NULL, NULL, @head_sha, 'github', NULL, @merged_by_login, @merged_at)
ON CONFLICT (workspace_id, pr_id) DO UPDATE SET pending = false, merged_at = EXCLUDED.merged_at,
    via = CASE WHEN m.head_sha = EXCLUDED.head_sha AND lower(m.merged_by_login) = lower(EXCLUDED.merged_by_login) THEN m.via ELSE EXCLUDED.via END,
    method = CASE WHEN m.head_sha = EXCLUDED.head_sha AND lower(m.merged_by_login) = lower(EXCLUDED.merged_by_login) THEN m.method END,
    merged_by_user = CASE WHEN m.head_sha = EXCLUDED.head_sha AND lower(m.merged_by_login) = lower(EXCLUDED.merged_by_login) THEN m.merged_by_user END,
    merged_by_login = CASE WHEN m.head_sha = EXCLUDED.head_sha AND lower(m.merged_by_login) = lower(EXCLUDED.merged_by_login) THEN m.merged_by_login
        ELSE EXCLUDED.merged_by_login END,
    head_sha = EXCLUDED.head_sha
WHERE m.pending
RETURNING via, method, merged_by_user, merged_by_login;
