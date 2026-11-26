-- copilot:query ListModels :many
SELECT model, tier, max_state_tokens, rpm_limit, available, input_price, output_price FROM llm.models WHERE connection_id = @connection_id ORDER BY tier, model;
