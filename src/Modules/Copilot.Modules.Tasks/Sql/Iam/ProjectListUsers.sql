-- copilot:query ProjectListUsers :many
-- copilot:no-workspace email and name of project members.
SELECT id, email, name FROM iam.users WHERE id = ANY(@ids);
