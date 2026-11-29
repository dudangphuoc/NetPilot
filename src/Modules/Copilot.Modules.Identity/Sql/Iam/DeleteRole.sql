-- copilot:query DeleteRole :scalar
-- copilot:no-workspace instance admins only: a custom role nobody holds (members or open invites); returns rows deleted
WITH d AS (DELETE FROM iam.roles r WHERE r.name = @name AND NOT r.builtin
             AND NOT EXISTS (SELECT 1 FROM iam.members m WHERE m.role = r.name)
             AND NOT EXISTS (SELECT 1 FROM iam.invites i WHERE i.role = r.name AND i.revoked_at IS NULL) RETURNING 1)
SELECT count(*)::int FROM d;
