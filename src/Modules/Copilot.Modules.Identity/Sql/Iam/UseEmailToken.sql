-- copilot:query UseEmailToken :scalar
UPDATE iam.email_tokens t SET used_at = @now
FROM iam.users u
WHERE t.token_hash = @token_hash AND t.purpose = @purpose AND t.used_at IS NULL AND t.expires_at > @now
  AND u.id = t.user_id AND u.disabled_at IS NULL
RETURNING t.user_id;
