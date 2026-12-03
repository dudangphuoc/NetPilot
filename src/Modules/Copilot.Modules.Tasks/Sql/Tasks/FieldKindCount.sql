-- copilot:query FieldKindCount :scalar
SELECT count(*)::int FROM tasks.project_fields WHERE workspace_id = @workspace_id AND project_id = @project_id AND kind = @kind;
