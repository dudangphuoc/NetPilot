-- copilot:query ListPolicies :many
SELECT feature, enabled, settings::text AS settings, updated_by, updated_at
FROM tasks.feature_policies WHERE workspace_id = @workspace_id ORDER BY feature;
