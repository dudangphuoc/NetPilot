-- copilot:query TouchSession :exec
UPDATE iam.sessions SET last_seen_at = @now WHERE id = @id;
