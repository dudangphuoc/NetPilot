-- Polling without a Jira webhook: a global connection may be saved without a webhook secret (the account is not a Jira admin). Then the
-- server stores a random secret nobody knows (signatures never match) and webhook = false. poll_minutes caps the time between two
-- incremental runs of every project that points at the connection (next run = the earlier of the cron and now + poll_minutes).
-- Existing rows have a webhook and keep a longer poll (15).
ALTER TABLE tasks_jira.global_connections ADD COLUMN webhook boolean NOT NULL DEFAULT true;
ALTER TABLE tasks_jira.global_connections ADD COLUMN poll_minutes integer NOT NULL DEFAULT 15 CHECK (poll_minutes BETWEEN 1 AND 60);
