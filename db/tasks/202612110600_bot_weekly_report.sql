-- BOT step weekly_report (plan 13 D38): exports the project's report layout to PDF and writes a snapshot.
-- The inline CHECKs of 202612101400 are named bot_jobs_kind_check and bot_runs_kind_check by Postgres.
ALTER TABLE tasks.bot_jobs DROP CONSTRAINT bot_jobs_kind_check;
ALTER TABLE tasks.bot_jobs ADD CONSTRAINT bot_jobs_kind_check
    CHECK (kind IN ('daily_digest', 'triage', 'pr_review', 'release_draft', 'sprint_report', 'weekly_report'));

ALTER TABLE tasks.bot_runs DROP CONSTRAINT bot_runs_kind_check;
ALTER TABLE tasks.bot_runs ADD CONSTRAINT bot_runs_kind_check
    CHECK (kind IN ('daily_digest', 'triage', 'pr_review', 'release_draft', 'sprint_report', 'weekly_report'));
