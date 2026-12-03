-- copilot:query ListPrsByNumbers :many
SELECT p.id, p.repo_id, r.owner, r.name, p.number, p.title, p.body, p.head_ref, p.base_ref, p.head_sha, p.state, p.draft, p.mergeable, p.checks,
       p.author_login, p.url, p.github_updated_at, p.merged_at, p.closed_at, p.synced_at
FROM tasks_github.pull_requests p JOIN tasks_github.repos r ON r.workspace_id = p.workspace_id AND r.id = p.repo_id
WHERE p.workspace_id = @workspace_id AND p.repo_id = @repo_id AND p.number = ANY(@numbers);
