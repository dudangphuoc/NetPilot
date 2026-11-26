-- copilot:query InsertChunk :exec
INSERT INTO knowledge.chunks (id, source_id, workspace_id, thread_id, ordinal, text, embedding, created_at)
VALUES (@id, @source_id, @workspace_id, @thread_id, @ordinal, @text, @embedding::vector, @now);
