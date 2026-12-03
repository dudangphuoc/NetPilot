-- copilot:query BotInsertUser :exec
-- The bot user of a project (D28): no password, no verified email, no Admin Dashboard, so it can never sign in.
INSERT INTO iam.users (id, email, name, is_instance_admin, created_at, admin_dashboard) VALUES (@id, @email, @name, false, @now, false);
