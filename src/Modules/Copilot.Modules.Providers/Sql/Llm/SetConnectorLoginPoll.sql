-- copilot:query SetConnectorLoginPoll :exec
UPDATE llm.connector_logins SET interval_seconds = @interval_seconds, next_poll_at = @next_poll_at WHERE id = @id;
