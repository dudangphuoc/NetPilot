-- copilot:query BotWorkspaceLive :scalar
-- copilot:no-workspace the bot runs only while the hidden workspace of its project is not deleted.
SELECT EXISTS (SELECT 1 FROM iam.workspaces WHERE id = @workspace_id AND deleted_at IS NULL);
