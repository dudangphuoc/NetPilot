-- copilot:query SetUserDisabled :exec
-- copilot:no-workspace instance admins only; disabled_at null = active
UPDATE iam.users SET disabled_at = @disabled_at WHERE id = @id;
