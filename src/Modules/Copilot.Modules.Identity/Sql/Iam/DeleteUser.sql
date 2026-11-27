-- copilot:query DeleteUser :exec
-- copilot:no-workspace instance admins only: a user without work data (runs, threads, files… keep the row, use disable)
WITH s AS (DELETE FROM iam.sessions WHERE user_id = @id),
     k AS (DELETE FROM iam.api_keys WHERE user_id = @id),
     m AS (DELETE FROM iam.members WHERE user_id = @id)
DELETE FROM iam.users WHERE id = @id;
