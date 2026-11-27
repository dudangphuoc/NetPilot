-- copilot:query EnqueueMail :exec
INSERT INTO iam.mail_outbox (id, kind, to_address, subject, text_body, html_body, created_at, send_after)
VALUES (@id, @kind, @to_address, @subject, @text_body, @html_body, @now, @now);
