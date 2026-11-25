-- copilot:query InsertChunk :exec
INSERT INTO mem.chunks (id, workspace_id, source_id, text, embedding)
VALUES (@id, @workspace_id, @source_id, @text, @embedding::real[]::vector);
