-- copilot:query UserStatusGet :scalar
-- copilot:no-workspace pending | active | offboarded of one account (plan 13 D5)
SELECT status FROM iam.users WHERE id = @id;
