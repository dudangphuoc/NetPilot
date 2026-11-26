-- copilot:query DeleteChunks :exec
-- copilot:no-workspace chunks of one source being (re)processed or deleted; the source id is checked by the caller
DELETE FROM knowledge.chunks WHERE source_id = @source_id;
