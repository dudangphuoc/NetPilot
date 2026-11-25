-- copilot:query RecordUsage :exec
INSERT INTO llm.usage (minute, connection_id, requests, errors, input_tokens, output_tokens)
VALUES (@minute, @connection_id, 1, @errors, @input_tokens, @output_tokens)
ON CONFLICT (connection_id, minute) DO UPDATE SET requests = llm.usage.requests + 1, errors = llm.usage.errors + excluded.errors,
    input_tokens = llm.usage.input_tokens + excluded.input_tokens, output_tokens = llm.usage.output_tokens + excluded.output_tokens;
