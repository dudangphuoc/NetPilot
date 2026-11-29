-- Runs of a thread (insights, the waiting dot of the thread list, C-32).
CREATE INDEX thread_runs_thread ON runs.thread_runs (thread_id);
