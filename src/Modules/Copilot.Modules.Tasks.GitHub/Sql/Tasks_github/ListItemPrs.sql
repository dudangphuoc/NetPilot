-- copilot:query ListItemPrs :many
-- PRs linked to one task, with the merge record and review counts (rounds = reviews, changes = 'changes' verdicts).
SELECT p.id, p.repo_id, r.owner, r.name, p.number, p.title, p.head_ref, p.head_sha, p.state, p.draft, p.mergeable, p.checks, p.author_login, p.url,
       l.linked_by, m.via AS merge_via, m.method AS merge_method, m.merged_by_login, coalesce(m.merged_at, p.merged_at) AS merged_at,
       (SELECT count(*)::int FROM tasks_github.reviews v WHERE v.workspace_id = p.workspace_id AND v.pr_id = p.id) AS review_rounds,
       (SELECT count(*)::int FROM tasks_github.reviews v WHERE v.workspace_id = p.workspace_id AND v.pr_id = p.id AND v.verdict = 'changes') AS changes_rounds,
       p.github_updated_at
FROM tasks_github.item_prs l
JOIN tasks_github.pull_requests p ON p.workspace_id = l.workspace_id AND p.id = l.pr_id
JOIN tasks_github.repos r ON r.workspace_id = p.workspace_id AND r.id = p.repo_id
LEFT JOIN tasks_github.merges m ON m.workspace_id = p.workspace_id AND m.pr_id = p.id AND NOT m.pending
WHERE l.workspace_id = @workspace_id AND l.item_id = @item_id AND l.unlinked_at IS NULL
ORDER BY p.github_updated_at DESC;
