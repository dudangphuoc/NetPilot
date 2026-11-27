-- copilot:query ClaimMail :one
-- The claim pushes send_after forward as a lease: a node that dies mid-send leaves the mail for a retry later.
UPDATE iam.mail_outbox SET attempts = attempts + 1, send_after = @lease_until
WHERE id = (SELECT id FROM iam.mail_outbox WHERE state = 'pending' AND send_after <= @now
            ORDER BY send_after LIMIT 1 FOR UPDATE SKIP LOCKED)
RETURNING id, to_address, subject, text_body, html_body, attempts;
