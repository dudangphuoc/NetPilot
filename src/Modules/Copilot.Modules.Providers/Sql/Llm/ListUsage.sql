-- copilot:query ListUsage :many
SELECT minute, requests, errors, input_tokens, output_tokens FROM llm.usage
WHERE connection_id = @connection_id AND minute >= @since ORDER BY minute;
