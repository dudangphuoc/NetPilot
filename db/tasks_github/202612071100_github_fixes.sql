-- Tasks.GitHub fixes (TASK-25, TASK-26).
-- checks_at: GitHub time of the check suite behind pull_requests.checks (updated_at of the webhook payload, or the sync time when the
-- reconciler read the live state). A check_suite webhook older than it is ignored, so a replayed signed body cannot roll checks back.
-- Existing rows get NULL: the next webhook or sync sets it.
ALTER TABLE tasks_github.pull_requests ADD COLUMN checks_at timestamptz;

-- pending: a site merge writes its intent before calling GitHub and commits it, so no row lock is held during the call. The intent
-- turns into the merge record when the call returns, or when GitHub's webhook for the same head arrives first (the merge then stays
-- via = 'site'). A failed call deletes it; an intent older than 5 minutes is taken over by the next attempt. Readers skip pending rows.
-- Existing rows are finished merges: false.
ALTER TABLE tasks_github.merges ADD COLUMN pending boolean NOT NULL DEFAULT false;
