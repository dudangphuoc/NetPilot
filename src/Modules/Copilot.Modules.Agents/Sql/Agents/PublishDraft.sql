-- copilot:query PublishDraft :exec
UPDATE agents.definitions SET state = 'published', published_at = @now, updated_at = @now
WHERE workspace_id = @workspace_id AND key = @key AND state = 'draft';
