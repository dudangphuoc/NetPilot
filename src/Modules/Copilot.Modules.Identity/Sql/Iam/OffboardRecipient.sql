-- copilot:query OffboardRecipient :scalar
-- copilot:no-workspace instance admins only: true when @id is an active, enabled account that can take over a leaver's work.
SELECT EXISTS (SELECT 1 FROM iam.users WHERE id = @id AND status = 'active' AND disabled_at IS NULL);
