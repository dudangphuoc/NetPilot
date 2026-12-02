-- copilot:query ContextInsertVersion :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
INSERT INTO knowledge.context_item_versions (item_id, version, kind, title, summary, content, content_sha256, created_by, created_at)
VALUES (@item_id, @version, @kind, @title, @summary, @content, @content_sha256, @created_by, @now);
