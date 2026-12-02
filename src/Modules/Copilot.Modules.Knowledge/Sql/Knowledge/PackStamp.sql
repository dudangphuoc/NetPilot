-- copilot:query PackStamp :one
-- When the source's pack was last written; a store move compares it before and after copying the source.
SELECT created_at FROM knowledge.packs WHERE workspace_id = @workspace_id AND source_id = @source_id;
