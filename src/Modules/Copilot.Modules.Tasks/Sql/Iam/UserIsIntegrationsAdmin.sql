-- copilot:query UserIsIntegrationsAdmin :scalar
-- copilot:no-workspace global integrations belong to the instance; the flag is per user (plan 13 D14).
SELECT EXISTS (SELECT 1 FROM iam.users WHERE id = @user_id AND (is_instance_admin OR integrations_admin));
