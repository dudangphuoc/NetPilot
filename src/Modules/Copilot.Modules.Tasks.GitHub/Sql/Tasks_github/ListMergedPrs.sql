-- copilot:query ListMergedPrs :many
-- PRs merged in [@from, @to) for the task PR source (release notes, quality).
SELECT p.id, p.repo_id, r.owner, r.name, p.number, p.title, p.head_ref, p.head_sha, p.state, p.draft, p.mergeable, p.checks, p.author_login, p.url,
       'auto'::text AS linked_by, m.via AS merge_via, m.method AS merge_method, m.merged_by_login, coalesce(m.merged_at, p.merged_at) AS merged_at,
       (SELECT count(*)::int FROM tasks_github.reviews v WHERE v.workspace_id = p.workspace_id AND v.pr_id = p.id) AS review_rounds,
       (SELECT count(*)::int FROM tasks_github.reviews v WHERE v.workspace_id = p.workspace_id AND v.pr_id = p.id AND v.verdict = 'changes') AS changes_rounds,
       p.github_updated_at
FROM tasks_github.pull_requests p
JOIN tasks_github.repos r ON r.workspace_id = p.workspace_id AND r.id = p.repo_id
LEFT JOIN tasks_github.merges m ON m.workspace_id = p.workspace_id AND m.pr_id = p.id AND NOT m.pending
WHERE p.workspace_id = @workspace_id AND p.merged_at >= @from AND p.merged_at < @to
ORDER BY p.merged_at;
