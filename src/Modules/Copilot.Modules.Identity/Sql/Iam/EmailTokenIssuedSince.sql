-- copilot:query EmailTokenIssuedSince :scalar
SELECT EXISTS (SELECT 1 FROM iam.email_tokens WHERE user_id = @user_id AND purpose = @purpose AND created_at > @since);
