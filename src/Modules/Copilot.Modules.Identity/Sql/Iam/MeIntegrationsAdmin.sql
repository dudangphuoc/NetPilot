-- copilot:query MeIntegrationsAdmin :scalar
-- copilot:no-workspace the caller's own account flag (plan 13 D14): shows the Connections context in Tasks.
SELECT EXISTS (SELECT 1 FROM iam.users WHERE id = @user_id AND (is_instance_admin OR integrations_admin));
