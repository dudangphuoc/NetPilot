-- copilot:query LayoutDelete :scalar
WITH gone AS (DELETE FROM tasks.report_layouts WHERE layout_key = @layout_key AND project_id IS NOT DISTINCT FROM @project_id::uuid AND owner_user_id IS NOT DISTINCT FROM @owner_user_id::uuid RETURNING 1)
SELECT count(*)::int FROM gone;
