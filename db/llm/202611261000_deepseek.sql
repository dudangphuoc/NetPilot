-- DeepSeek provider type (C-28): its own adapter because reasoning_content must round-trip with tools.
ALTER TABLE llm.connections DROP CONSTRAINT connections_provider_type_check;
ALTER TABLE llm.connections ADD CONSTRAINT connections_provider_type_check
    CHECK (provider_type IN ('open_ai_compatible', 'anthropic', 'type_safe', 'deep_seek'));
