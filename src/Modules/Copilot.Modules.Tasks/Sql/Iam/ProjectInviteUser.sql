-- copilot:query ProjectInviteUser :one
-- copilot:no-workspace email, name and status of one account: invites match the email, only active accounts join (plan 13 D9).
SELECT id, email, name, status FROM iam.users WHERE id = @id;
