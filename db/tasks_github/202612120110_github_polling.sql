-- GitHub without webhooks: the webhook secret of a global connection is optional (no repo admin rights or no public endpoint needed);
-- every repo of a project bound to a connection is polled every poll_minutes (1–60, default 2). poll_etag is the ETag of the last
-- "pulls sorted by updated" page (If-None-Match; a 304 does not count against the rate limit); poll_cursor is the newest updated_at seen.
ALTER TABLE tasks_github.global_connections ALTER COLUMN webhook_secret DROP NOT NULL;
ALTER TABLE tasks_github.global_connections ADD COLUMN poll_minutes integer NOT NULL DEFAULT 2 CHECK (poll_minutes BETWEEN 1 AND 60);
ALTER TABLE tasks_github.repos ADD COLUMN poll_etag text CHECK (poll_etag IS NULL OR length(poll_etag) <= 200);
ALTER TABLE tasks_github.repos ADD COLUMN poll_cursor timestamptz;
