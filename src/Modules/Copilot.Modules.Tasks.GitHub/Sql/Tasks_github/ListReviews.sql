-- copilot:query ListReviews :many
SELECT id, pr_id, source, author, author_user_id, verdict, body, findings::text AS findings, head_sha, github_review_id, submitted_at
FROM tasks_github.reviews
WHERE workspace_id = @workspace_id AND pr_id = @pr_id
ORDER BY submitted_at, id;
