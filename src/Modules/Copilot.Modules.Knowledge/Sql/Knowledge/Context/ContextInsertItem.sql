-- copilot:query ContextInsertItem :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
INSERT INTO knowledge.context_items (id, pack_id, path, kind, kind_manual, title, summary, summary_manual, summary_source_sha256, content, content_sha256,
                                     version, external_version, connector_id, embed_status, created_at, updated_at)
VALUES (@id, @pack_id, @path, @kind, @kind_manual, @title, @summary, @summary_manual, @summary_source_sha256, @content, @content_sha256,
        1, @external_version, @connector_id, 'queued', @now, @now);
