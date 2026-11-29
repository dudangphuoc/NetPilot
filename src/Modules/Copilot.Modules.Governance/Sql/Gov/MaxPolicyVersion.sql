-- copilot:query MaxPolicyVersion :scalar
SELECT coalesce(max(version), 0) FROM gov.policies WHERE workspace_id = @workspace_id;
