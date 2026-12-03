-- copilot:query CountEnabled :scalar
-- Keys among the core key and @feature that are not switched off (1 for the core key alone, 2 otherwise).
-- A missing row counts as enabled; only a row with enabled = false turns a feature off (D37).
SELECT (CASE WHEN @feature = 'tasks' THEN 1 ELSE 2 END) - count(*)::int FROM tasks.feature_policies
WHERE workspace_id = @workspace_id AND NOT enabled AND feature IN ('tasks', @feature);
