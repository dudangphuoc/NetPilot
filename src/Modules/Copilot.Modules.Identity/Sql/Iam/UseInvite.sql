-- copilot:query UseInvite :exec
-- copilot:no-workspace counts one use of a usable code (GetInvite checked it in the same transaction)
UPDATE iam.invites SET uses = uses + 1 WHERE code = @code;
