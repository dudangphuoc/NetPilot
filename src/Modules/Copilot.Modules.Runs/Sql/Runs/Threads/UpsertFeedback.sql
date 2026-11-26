-- copilot:query UpsertFeedback :exec
-- copilot:no-workspace keyed by (message, user); workspace_id is copied from the thread for listing
INSERT INTO runs.feedback (message_id, user_id, workspace_id, rating, reason, created_at, updated_at)
VALUES (@message_id, @user_id, @workspace_id, @rating, @reason, @now, @now)
ON CONFLICT (message_id, user_id) DO UPDATE SET rating = EXCLUDED.rating, reason = EXCLUDED.reason, updated_at = EXCLUDED.updated_at;
