-- copilot:query GetPasswordHash :scalar
SELECT password_hash FROM iam.users WHERE id = @id;
