-- copilot:query ListSources :many
-- The workspace knowledge base (thread-scoped chat attachments only when @include_threads).
SELECT id, thread_id, file_id, name, media_type, status, stage, error, chunks, entities, relations, created_by, created_at, updated_at
FROM knowledge.sources WHERE workspace_id = @workspace_id AND deleted_at IS NULL AND (@include_threads OR thread_id IS NULL)
ORDER BY created_at DESC LIMIT 500;
