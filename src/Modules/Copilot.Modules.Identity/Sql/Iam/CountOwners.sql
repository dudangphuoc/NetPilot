-- copilot:query CountOwners :scalar
SELECT count(*)::int FROM iam.members WHERE workspace_id = @workspace_id AND role = 'owner';
