-- copilot:query UpsertModel :exec
INSERT INTO llm.models (connection_id, model, tier, max_state_tokens, rpm_limit, available, input_price, output_price)
VALUES (@connection_id, @model, @tier, @max_state_tokens, @rpm_limit, @available, @input_price, @output_price)
ON CONFLICT (connection_id, model) DO UPDATE SET tier = excluded.tier, max_state_tokens = excluded.max_state_tokens,
    rpm_limit = excluded.rpm_limit, available = excluded.available, input_price = excluded.input_price, output_price = excluded.output_price;
