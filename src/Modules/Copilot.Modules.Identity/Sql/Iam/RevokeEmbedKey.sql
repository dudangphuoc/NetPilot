-- copilot:query RevokeEmbedKey :exec
UPDATE iam.embed_keys SET revoked_at = @now WHERE id = @id AND workspace_id = @workspace_id AND revoked_at IS NULL;
