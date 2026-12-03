-- copilot:query BotInsertThread :exec
-- The fixed "BOT" thread of a project, owned by its bot user in the hidden workspace (D28).
INSERT INTO runs.threads (id, workspace_id, user_id, agent, title, created_at, updated_at) VALUES (@id, @workspace_id, @user_id, @agent, @title, @now, @now);
