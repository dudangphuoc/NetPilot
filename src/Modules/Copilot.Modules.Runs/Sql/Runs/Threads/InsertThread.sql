-- copilot:query InsertThread :exec
INSERT INTO runs.threads (id, workspace_id, user_id, agent, title, created_at, updated_at) VALUES (@id, @workspace_id, @user_id, @agent, @title, @now, @now);
