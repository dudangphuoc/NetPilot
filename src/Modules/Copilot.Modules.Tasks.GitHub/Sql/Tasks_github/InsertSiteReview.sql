-- copilot:query InsertSiteReview :exec
-- A site review posted to GitHub carries the GitHub review id; if the webhook copy arrived first it becomes the site review.
INSERT INTO tasks_github.reviews (id, workspace_id, pr_id, source, author, author_user_id, verdict, body, findings, head_sha, github_review_id,
    submitted_at, created_at)
VALUES (@id, @workspace_id, @pr_id, 'site', @author, @author_user_id, @verdict, @body, @findings::jsonb, @head_sha, @github_review_id, @now, @now)
ON CONFLICT (workspace_id, github_review_id) WHERE github_review_id IS NOT NULL DO UPDATE SET source = 'site', author = EXCLUDED.author,
    author_user_id = EXCLUDED.author_user_id, findings = EXCLUDED.findings;
