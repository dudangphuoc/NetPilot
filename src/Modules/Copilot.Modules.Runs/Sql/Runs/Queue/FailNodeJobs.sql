-- copilot:query FailNodeJobs :exec
-- At start-up: jobs this node had taken before it stopped (their runs are swept to interrupted).
UPDATE runs.queue SET state = 'failed', done_at = @now WHERE state = 'taken' AND locked_by = @node;
