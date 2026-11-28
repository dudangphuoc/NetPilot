-- copilot:query InsertSource :exec
INSERT INTO knowledge.sources (id, workspace_id, thread_id, file_id, name, media_type, status, created_by, created_at, updated_at, owner_user_id, instance_wide)
VALUES (@id, @workspace_id, @thread_id, @file_id, @name, @media_type, 'queued', @created_by, @now, @now, @owner_user_id, @instance_wide);
