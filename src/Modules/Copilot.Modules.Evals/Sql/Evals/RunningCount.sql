-- copilot:query RunningCount :scalar
SELECT count(*)::int FROM evals.runs WHERE workspace_id = @workspace_id AND status = 'running' AND started_at > @since;
