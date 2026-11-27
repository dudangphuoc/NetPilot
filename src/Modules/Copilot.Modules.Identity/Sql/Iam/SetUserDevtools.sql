-- copilot:query SetUserDevtools :exec
-- copilot:no-workspace instance admins only (and sign-up for the new user)
UPDATE iam.users SET devtools = @devtools WHERE id = @id;
