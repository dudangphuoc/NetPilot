-- copilot:query ListWorkspacePrs :many
-- PRs of every repo of the workspace, latest GitHub activity first; @state '' = any state (open | closed | merged).
SELECT p.id, p.repo_id, r.owner, r.name, p.number, p.title, p.head_ref, p.head_sha, p.state, p.draft, p.mergeable, p.checks, p.author_login, p.url,
       coalesce((SELECT min(l.linked_by) FROM tasks_github.item_prs l
                 WHERE l.workspace_id = p.workspace_id AND l.pr_id = p.id AND l.unlinked_at IS NULL), '') AS linked_by,
       m.via AS merge_via, m.method AS merge_method, m.merged_by_login, coalesce(m.merged_at, p.merged_at) AS merged_at,
       (SELECT count(*)::int FROM tasks_github.reviews v WHERE v.workspace_id = p.workspace_id AND v.pr_id = p.id) AS review_rounds,
       (SELECT count(*)::int FROM tasks_github.reviews v WHERE v.workspace_id = p.workspace_id AND v.pr_id = p.id AND v.verdict = 'changes') AS changes_rounds,
       p.github_updated_at
FROM tasks_github.pull_requests p
JOIN tasks_github.repos r ON r.workspace_id = p.workspace_id AND r.id = p.repo_id
LEFT JOIN tasks_github.merges m ON m.workspace_id = p.workspace_id AND m.pr_id = p.id AND NOT m.pending
WHERE p.workspace_id = @workspace_id AND (@state = '' OR p.state = @state)
ORDER BY p.github_updated_at DESC, p.id
LIMIT @limit;
