-- Model prices (C-34): USD per 1 million input / output tokens, set by an admin per connection model; the provider
-- client turns each call's usage into a cost (micro-USD) that runs add up. NULL = unknown (cost shown as —).
ALTER TABLE llm.models ADD COLUMN input_price numeric(12, 4), ADD COLUMN output_price numeric(12, 4);
