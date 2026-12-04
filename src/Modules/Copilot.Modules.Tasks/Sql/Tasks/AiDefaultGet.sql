-- copilot:query AiDefaultGet :one
-- copilot:no-workspace instance-wide default AI provider of Tasks (one row, id = 1); none until an admin saves it.
SELECT connection_id, model FROM tasks.ai_default WHERE id = 1;
