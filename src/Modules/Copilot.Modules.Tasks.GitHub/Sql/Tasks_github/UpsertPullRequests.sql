-- copilot:query UpsertPullRequests :exec
-- One row per PR (arrays of equal length). A stored PR is only overwritten by data at least as new as what it holds, so a late
-- webhook cannot roll a PR back; mergeable stays known while the head does not move.
INSERT INTO tasks_github.pull_requests (id, workspace_id, repo_id, number, title, body, head_ref, base_ref, head_sha, state, draft, mergeable,
    author_login, url, github_updated_at, merged_at, closed_at, synced_at)
SELECT t.id, @workspace_id, @repo_id, t.number, t.title, t.body, t.head_ref, t.base_ref, t.head_sha, t.state, t.draft, t.mergeable, t.author_login,
       t.url, t.github_updated_at, t.merged_at, t.closed_at, @now
FROM unnest(@ids::uuid[], @numbers::int[], @titles::text[], @bodies::text[], @head_refs::text[], @base_refs::text[], @head_shas::text[],
            @states::text[], @drafts::bool[], @mergeables::bool[], @author_logins::text[], @urls::text[], @github_updated_ats::timestamptz[],
            @merged_ats::timestamptz[], @closed_ats::timestamptz[])
     AS t(id, number, title, body, head_ref, base_ref, head_sha, state, draft, mergeable, author_login, url, github_updated_at, merged_at, closed_at)
ON CONFLICT (workspace_id, repo_id, number) DO UPDATE SET title = EXCLUDED.title, body = EXCLUDED.body, head_ref = EXCLUDED.head_ref,
    base_ref = EXCLUDED.base_ref, head_sha = EXCLUDED.head_sha, state = EXCLUDED.state, draft = EXCLUDED.draft,
    mergeable = coalesce(EXCLUDED.mergeable, CASE WHEN tasks_github.pull_requests.head_sha = EXCLUDED.head_sha THEN tasks_github.pull_requests.mergeable END),
    checks = CASE WHEN tasks_github.pull_requests.head_sha = EXCLUDED.head_sha THEN tasks_github.pull_requests.checks ELSE 'none' END,
    checks_at = CASE WHEN tasks_github.pull_requests.head_sha = EXCLUDED.head_sha THEN tasks_github.pull_requests.checks_at END,
    author_login = EXCLUDED.author_login, url = EXCLUDED.url, github_updated_at = EXCLUDED.github_updated_at, merged_at = EXCLUDED.merged_at,
    closed_at = EXCLUDED.closed_at, synced_at = EXCLUDED.synced_at
WHERE tasks_github.pull_requests.github_updated_at <= EXCLUDED.github_updated_at;
