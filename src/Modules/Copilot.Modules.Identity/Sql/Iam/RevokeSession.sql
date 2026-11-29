-- copilot:query RevokeSession :exec
UPDATE iam.sessions SET revoked_at = @now WHERE id = @id AND revoked_at IS NULL;
