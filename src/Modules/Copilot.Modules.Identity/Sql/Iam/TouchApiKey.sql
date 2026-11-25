-- copilot:query TouchApiKey :exec
-- copilot:no-workspace updates one key by id
UPDATE iam.api_keys SET last_used_at = @now WHERE id = @id AND (last_used_at IS NULL OR last_used_at < @now - interval '1 minute');
