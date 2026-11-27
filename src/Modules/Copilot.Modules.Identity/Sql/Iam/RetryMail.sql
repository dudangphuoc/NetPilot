-- copilot:query RetryMail :exec
UPDATE iam.mail_outbox
SET state = CASE WHEN @give_up THEN 'failed' ELSE 'pending' END, send_after = @retry_at, last_error = @error,
    text_body = CASE WHEN @give_up THEN '' ELSE text_body END, html_body = CASE WHEN @give_up THEN '' ELSE html_body END
WHERE id = @id;
