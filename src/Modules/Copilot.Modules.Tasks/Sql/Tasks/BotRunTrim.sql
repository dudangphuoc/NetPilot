-- copilot:query BotRunTrim :exec
-- Keeps the 50 newest bot runs of a project (C-55 pattern).
DELETE FROM tasks.bot_runs WHERE workspace_id = @workspace_id AND project_id = @project_id
  AND id NOT IN (SELECT id FROM tasks.bot_runs WHERE workspace_id = @workspace_id AND project_id = @project_id ORDER BY created_at DESC, id DESC LIMIT 50);
