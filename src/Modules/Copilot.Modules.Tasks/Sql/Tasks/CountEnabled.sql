-- copilot:query CountEnabled :scalar
-- Enabled rows among the core key and @feature (1 or 2 distinct keys); a missing row counts as disabled (D5, D24).
SELECT count(*)::int FROM tasks.feature_policies
WHERE workspace_id = @workspace_id AND enabled AND feature IN ('tasks', @feature);
