-- copilot:query MarkMailSent :exec
UPDATE iam.mail_outbox SET state = 'sent', sent_at = @now, last_error = NULL, text_body = '', html_body = '' WHERE id = @id;
