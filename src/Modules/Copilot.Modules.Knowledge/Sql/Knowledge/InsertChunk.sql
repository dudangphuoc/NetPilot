-- copilot:query InsertChunk :exec
-- The chunk copies its source's owner so search filters on chunks alone.
INSERT INTO knowledge.chunks (id, source_id, workspace_id, thread_id, ordinal, text, embedding, created_at, owner_user_id)
VALUES (@id, @source_id, @workspace_id, @thread_id, @ordinal, @text, @embedding::vector, @now,
        (SELECT owner_user_id FROM knowledge.sources WHERE id = @source_id));
