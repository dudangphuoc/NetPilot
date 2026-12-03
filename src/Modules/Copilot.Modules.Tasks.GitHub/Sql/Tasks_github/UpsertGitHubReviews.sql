-- copilot:query UpsertGitHubReviews :many
-- Reviews read from GitHub (arrays of equal length); a review the site posted keeps source 'site'. inserted = first time seen.
INSERT INTO tasks_github.reviews (id, workspace_id, pr_id, source, author, verdict, body, head_sha, github_review_id, submitted_at, created_at)
SELECT t.id, @workspace_id, @pr_id, 'github', t.author, t.verdict, t.body, t.head_sha, t.github_review_id, t.submitted_at, @now
FROM unnest(@ids::uuid[], @authors::text[], @verdicts::text[], @bodies::text[], @head_shas::text[], @github_review_ids::bigint[],
            @submitted_ats::timestamptz[]) AS t(id, author, verdict, body, head_sha, github_review_id, submitted_at)
ON CONFLICT (workspace_id, github_review_id) WHERE github_review_id IS NOT NULL DO UPDATE SET verdict = EXCLUDED.verdict, body = EXCLUDED.body
    WHERE tasks_github.reviews.source = 'github'
RETURNING github_review_id, (xmax = 0) AS inserted;
